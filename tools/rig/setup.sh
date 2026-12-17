#!/bin/sh
# Build the test rig: a private copy of the game and of its Wine prefix, BepInEx installed in the
# copy, the prefix's audio switched off, the owner's saves backed up once, and the game
# decompiled. Each step is skipped when already done, so it is safe to run again.
#   tools/rig/setup.sh [rig path]        (default ~/sfk-rig)
# The copies are APFS clones, so they take seconds and almost no disk space. Nothing under
# Steam's folder is ever written.
set -e
here=$(cd "$(dirname "$0")" && pwd)
. "$here/common.sh"

BEPINEX_VERSION=5.4.23.4
BEPINEX_ZIP="BepInEx_win_x64_$BEPINEX_VERSION.zip"
BEPINEX_URL="https://github.com/BepInEx/BepInEx/releases/download/v$BEPINEX_VERSION/$BEPINEX_ZIP"

rig="${1:-$HOME/sfk-rig}"
mkdir -p "$rig"
rig=$(cd "$rig" && pwd -P)
steam=$(cd "$STEAM_ROOT" && pwd -P)
case "$rig/" in "$steam"/*|*/steamapps/*|*/Steam/*) die "refusing a path under Steam's folder: $rig" ;; esac
steamapps="$STEAM_ROOT/steamapps"
mkdir -p "$rig/compatdata" "$rig/tools" "$rig/saves" "$rig/logs"

owner_game_running && die "the game is running from Steam: close it first, so the copies are consistent"

real_saves="$steamapps/compatdata/$APP_ID/pfx/$SAVES_SUBDIR"
if [ ! -e "$rig/owner-saves-backup" ]; then
  if [ -d "$real_saves" ]; then cp -cR "$real_saves" "$rig/owner-saves-backup"; else mkdir "$rig/owner-saves-backup"; fi
  chmod -R a-w "$rig/owner-saves-backup"
  echo "backed up the owner's saves (read only)"
fi

if [ ! -e "$rig/game" ]; then
  cp -cR "$steamapps/common/$GAME_NAME" "$rig/game"
  echo "cloned the game"
fi

if [ ! -e "$rig/compatdata/$APP_ID" ]; then
  cp -cR "$steamapps/compatdata/$APP_ID" "$rig/compatdata/$APP_ID"
  echo "cloned the Wine prefix"
fi

# No audio driver in the rig prefix: the game gets no sound device at all, so nothing it or
# any library in it does can make a sound. (An empty driver list is Wine's documented way.)
user_reg="$rig/compatdata/$APP_ID/pfx/user.reg"
if ! grep -q '^\[Software\\\\Wine\\\\Drivers\]' "$user_reg"; then
  printf '\n[Software\\\\Wine\\\\Drivers] %s\n#time=1dc0000000000000\n"Audio"=""\n' "$(date +%s)" >> "$user_reg"
  echo "switched the prefix's audio driver off"
fi

if [ ! -f "$rig/game/BepInEx/core/BepInEx.dll" ]; then
  zip="$rig/tools/$BEPINEX_ZIP"
  if [ ! -f "$zip" ]; then
    curl -fsSL -o "$zip.part" "$BEPINEX_URL"
    mv "$zip.part" "$zip"
  fi
  unzip -q -o "$zip" -d "$rig/game"
  echo "installed BepInEx $BEPINEX_VERSION"
fi

# BepInEx settings the mod relies on: its manager object survives scene loads, and the log goes
# to disk only. Written once; BepInEx keeps the file.
cfg="$rig/game/BepInEx/config/BepInEx.cfg"
if [ ! -f "$cfg" ]; then
  mkdir -p "$(dirname "$cfg")"
  cat > "$cfg" <<'CFG'
[Chainloader]
HideManagerGameObject = true

[Logging.Console]
Enabled = false

[Logging.Disk]
Enabled = true
AppendLog = false
LogLevels = Fatal, Error, Warning, Message, Info
CFG
  echo "wrote BepInEx.cfg"
fi

if [ ! -d "$rig/game-source/SuperFantasyKingdom" ]; then
  if [ ! -x "$rig/tools/ilspy/ilspycmd" ]; then
    dotnet tool install ilspycmd --tool-path "$rig/tools/ilspy"
  fi
  managed="$rig/game/$GAME_NAME"_Data/Managed
  mkdir -p "$rig/game-source"
  "$rig/tools/ilspy/ilspycmd" -p -o "$rig/game-source" -r "$managed" "$managed/Assembly-CSharp.dll"
  echo "decompiled Assembly-CSharp to $rig/game-source"
fi

echo "rig ready at $rig"
