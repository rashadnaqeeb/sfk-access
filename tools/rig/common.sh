# Shared by the rig scripts. Source it; do not run it.
# The rig is a private copy of the game and its Wine prefix (default ~/sfk-rig), so nothing here
# may ever point into Steam's own folders.

APP_ID=2289750
GAME_NAME="Super Fantasy Kingdom"
STEAM_ROOT="$HOME/Library/Application Support/Steam"
DEV_PORT="${SFK_DEV_PORT:-8775}"
DEV_URL="http://127.0.0.1:$DEV_PORT"
SAVES_SUBDIR="drive_c/users/steamuser/AppData/LocalLow/Super Fantasy Games/Super Fantasy Kingdom"

die() { echo "error: $*" >&2; exit 1; }

# rig_path <arg>: print the absolute rig path, refusing anything under Steam's folder.
rig_path() {
  [ -n "${1:-}" ] || die "give the rig path, for example: $0 ~/sfk-rig"
  [ -d "$1" ] || die "no such folder: $1"
  rig=$(cd "$1" && pwd -P)
  steam=$(cd "$STEAM_ROOT" 2>/dev/null && pwd -P || echo "$STEAM_ROOT")
  case "$rig/" in
    "$steam"/*|*/steamapps/*|*/Steam/*) die "refusing a path under Steam's folder: $rig" ;;
  esac
  [ -f "$rig/game/$GAME_NAME.exe" ] || die "$rig/game is not a copy of the game (run setup.sh first)"
  printf '%s\n' "$rig"
}

rig_plugin_dir() { printf '%s\n' "$1/game/BepInEx/plugins/SFKAccess"; }
rig_prefix() { printf '%s\n' "$1/compatdata/$APP_ID/pfx"; }
rig_saves_dir() { printf '%s\n' "$1/compatdata/$APP_ID/pfx/$SAVES_SUBDIR"; }

# The rig's game processes, if any. Wine shows the path with Z: and backslashes, the launcher
# shows the Mac path, so match the rig's full path with either separator. The owner's real game
# never matches.
rig_pids() {
  pattern=$(printf '%s' "$1/game/$GAME_NAME.exe" | sed -e 's/[.[\*^$()+?{|]/\\&/g' -e 's#/#[/\\\\]#g')
  pgrep -f "$pattern" 2>/dev/null || true
}

rig_running() { [ -n "$(rig_pids "$1")" ]; }

# The owner's own copy of the game, started by Steam. The rig must not run beside it: both attach
# to Steam as the same game.
owner_game_running() {
  pgrep -f "steamapps[/\\\\]common[/\\\\]$GAME_NAME[/\\\\]" > /dev/null 2>&1
}

# dev_up <rig>: the dev server answers AND it is this rig's game.
dev_up() {
  curl -s -m 2 "$DEV_URL/health" 2>/dev/null | grep '^plugin folder: ' | tr '\\' '/' | grep -qF "$1/game/"
}
