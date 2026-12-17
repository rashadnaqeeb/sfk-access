using System;
using System.Collections.Generic;
using SFKAccess.Events.Core;
using SFKAccess.Map;
using SFKAccess.Settings;
using SuperFantasyKingdom;
using UnityEngine;

namespace SFKAccess.Events {
	/// <summary>
	/// The one dispatcher of game events, after Stormwatcher's. An event is one registration: its
	/// name and settings group, and a hook that subscribes to the game and says what happened.
	/// Registering it adds its switch to the settings tree.
	///
	/// Hooks run each time a run's kingdom has finished loading, and everything they subscribed is
	/// undone when the run ends (the game loads its scene anew for each) or the module unloads.
	/// So nothing is announced while a run loads, and a hot reload doubles nothing.
	///
	/// Lines go through <see cref="EventPipeline"/> (batching, collapsing, order), are spoken
	/// queued, never interrupting, and are kept in the history buffer.
	/// </summary>
	internal static class GameEvents {
		/// <summary>How long after a run starts events stay silent: the game fires a burst of its
		/// own while the kingdom settles in.</summary>
		public const double StartGraceSeconds = 2;

		private sealed class Registration {
			public EventDef Def;
			public Action<EventScope> Hook;
			public bool Tavern;
		}

		private static readonly List<Registration> _registrations = new List<Registration>();
		private static readonly Dictionary<EventDef, BoolSetting> _switches = new Dictionary<EventDef, BoolSetting>();
		private static EventPipeline _pipeline;
		private static EventSession _kingdom;
		private static EventSession _tavern;
		private static double _hushedUntil;
		private static bool _ticked;

		/// <summary>The history of spoken events. Null until <see cref="Start"/>.</summary>
		public static EventHistory History { get; private set; }

		/// <summary>Register an event of the kingdom. Call from an area's RegisterSettings.
		/// <paramref name="hook"/> runs every time a run's kingdom has loaded.</summary>
		public static EventDef Kingdom(string key, string group, string labelKey, Action<EventScope> hook,
			bool on = true, int priority = 0, double repeatSeconds = 0)
			=> Register(key, group, labelKey, hook, on, priority, repeatSeconds, tavern: false);

		/// <summary>Register an event of the tavern, where the nights are spent. <paramref name="hook"/>
		/// runs every time the tavern's scene has loaded.</summary>
		public static EventDef Tavern(string key, string group, string labelKey, Action<EventScope> hook,
			bool on = true, int priority = 0, double repeatSeconds = 0)
			=> Register(key, group, labelKey, hook, on, priority, repeatSeconds, tavern: true);

		private static EventDef Register(string key, string group, string labelKey, Action<EventScope> hook,
			bool on, int priority, double repeatSeconds, bool tavern) {
			if (hook == null) throw new ArgumentNullException(nameof(hook));
			var def = new EventDef(key, group, labelKey, on, priority, repeatSeconds);
			_switches[def] = EventSettings.Add(def);
			_registrations.Add(new Registration { Def = def, Hook = hook, Tavern = tavern });
			return def;
		}

		/// <summary>Whether the player has this event switched on.</summary>
		public static bool Enabled(EventDef def)
			=> def != null && (!_switches.TryGetValue(def, out var setting) || setting.Value);

		/// <summary>After the settings have loaded: the pipeline and the history.</summary>
		public static void Start() {
			History = new EventHistory();
			_pipeline = new EventPipeline {
				Enabled = Enabled,
				Repeated = (text, count) => Localization.Plurals.Text("events.repeated", count, new { text, count }),
				Speak = text => Tts.Speak(text), // queued: an event never cuts off what is being said
				Record = (text, place) => History.Append(TextUtil.StripRichText(text), place),
			};
		}

		/// <summary>Every frame: follow the game in and out of runs, run the hooks' polls, speak
		/// what is due.</summary>
		public static void Tick() {
			if (_pipeline == null) return;
			double now = Time.unscaledTimeAsDouble;
			bool first = !_ticked;
			_ticked = true;
			Follow(ref _kingdom, KingdomMap.Loaded ? GameManager.Instance : null, tavern: false, now, resumed: first);
			var tavernNow = SuperFantasyKingdom.Tavern.TavernManager.Instance;
			Follow(ref _tavern, tavernNow != null && tavernNow.isActiveAndEnabled && !UI.Controls.GameState.Loading ? tavernNow : null,
				tavern: true, now, resumed: first);
			_kingdom?.Run(now);
			_tavern?.Run(now);
			_pipeline.Tick(now);
		}

		// One session per scene: the game loads the kingdom anew each morning and the tavern each
		// night, and builds its managers anew with each.
		private static void Follow(ref EventSession session, object owner, bool tavern, double now, bool resumed) {
			if (ReferenceEquals(session?.Owner, owner)) return;
			if (session != null) {
				session.Dispose();
				session = null;
				_pipeline.Clear();
			}
			if (owner == null) return;
			// The history is kept across runs and days: the game may load its scene anew for a day,
			// and the night's lines are still worth reading in the morning.
			// Known before the hooks run, so they can tell what was already so.
			session = new EventSession(owner, now) { Resumed = resumed };
			foreach (var registration in _registrations) {
				if (registration.Tavern != tavern) continue;
				try {
					registration.Hook(new EventScope(registration.Def, session));
				} catch (Exception e) {
					Main.Log?.Error("[events] " + registration.Def.Key + " could not hook the game: " + e);
				}
			}
		}

		/// <summary>Hand a line to the pipeline. Hooks speak through their <see cref="EventScope"/>.</summary>
		internal static bool Raise(EventLine line) {
			if (_pipeline == null) return false;
			double now = Time.unscaledTimeAsDouble;
			if (now < _hushedUntil) return false;
			return _pipeline.Raise(line, now);
		}

		/// <summary>Drop the lines that are waiting to be spoken and stay silent for a moment: a
		/// screen is about to say what they lead up to.</summary>
		public static void Hush(double seconds) {
			_pipeline?.DropPending();
			_hushedUntil = Time.unscaledTimeAsDouble + seconds;
		}

		/// <summary>Undo everything (module Dispose).</summary>
		public static void Dispose() {
			_kingdom?.Dispose();
			_kingdom = null;
			_tavern?.Dispose();
			_tavern = null;
			_registrations.Clear();
			_switches.Clear();
			_pipeline = null;
			_ticked = false;
			_hushedUntil = 0;
			History = null;
		}
	}

	/// <summary>One day's kingdom or one night's tavern: what the hooks subscribed and poll, undone
	/// together when the scene goes.</summary>
	internal sealed class EventSession: IDisposable {
		private sealed class Poll {
			public double Every;
			public double Next;
			public Action Run;
			public string Owner;
		}

		private readonly List<Action> _undo = new List<Action>();
		private readonly List<Poll> _polls = new List<Poll>();
		private readonly List<KeyValuePair<string, Action>> _deferred = new List<KeyValuePair<string, Action>>();

		/// <summary>The run's game manager: a new one means a new run.</summary>
		public object Owner { get; }
		public double StartedAt { get; }
		public bool Disposed { get; private set; }

		/// <summary>The mod was loaded anew during this run: what was already so has been said.</summary>
		public bool Resumed { get; set; }

		public EventSession(object owner, double now) {
			Owner = owner;
			StartedAt = now;
		}

		public void AddUndo(Action undo) {
			if (undo != null) _undo.Add(undo);
		}

		public void AddPoll(string owner, double seconds, Action run)
			=> _polls.Add(new Poll { Owner = owner, Every = seconds, Next = StartedAt + seconds, Run = run });

		public void Defer(string owner, Action run) => _deferred.Add(new KeyValuePair<string, Action>(owner, run));

		public void Run(double now) {
			if (_deferred.Count > 0) {
				var due = _deferred.ToArray();
				_deferred.Clear();
				foreach (var pair in due) Guard(pair.Key, pair.Value);
			}
			foreach (var poll in _polls) {
				if (now < poll.Next) continue;
				poll.Next = now + poll.Every;
				Guard(poll.Owner, poll.Run);
			}
		}

		// One event that throws must not take the others with it. The same failure is logged once.
		public static void Guard(string owner, Action run) {
			try {
				run();
			} catch (Exception e) {
				LogOnce.Error("[events] " + owner, e);
			}
		}

		public void Dispose() {
			Disposed = true;
			foreach (var undo in _undo) {
				try { undo(); } catch (Exception e) { Main.Log?.Error("[events] unsubscribe: " + e.Message); }
			}
			_undo.Clear();
			_polls.Clear();
			_deferred.Clear();
		}
	}

	/// <summary>
	/// What an event's hook works with: subscribe to the game, and say what happened. Bound to one
	/// event and one run.
	/// </summary>
	internal sealed class EventScope {
		private readonly EventSession _session;

		public EventDef Event { get; }

		public EventScope(EventDef def, EventSession session) {
			Event = def;
			_session = session;
		}

		/// <summary>True while the run is still settling in. <see cref="Say"/> is silent then.</summary>
		public bool Starting => Time.unscaledTimeAsDouble - _session.StartedAt < GameEvents.StartGraceSeconds;

		/// <summary>See <see cref="EventSession.Resumed"/>.</summary>
		public bool Resumed => _session.Resumed;

		/// <summary>Seconds since the run started.</summary>
		public double Age => Time.unscaledTimeAsDouble - _session.StartedAt;

		/// <summary>Whether the player has this event switched on. <see cref="Say"/> checks it;
		/// ask only to skip work.</summary>
		public bool Enabled => GameEvents.Enabled(Event);

		/// <summary>Subscribe to one of the game's C# events for this run:
		/// <c>e.On&lt;int&gt;(h =&gt; DaytimeManager.OnDayStart += h, h =&gt; DaytimeManager.OnDayStart -= h, day =&gt; …)</c>.</summary>
		public void On<T>(Action<Action<T>> add, Action<Action<T>> remove, Action<T> handler) {
			string owner = Event.Key;
			Action<T> wrapped = value => {
				if (_session.Disposed) return;
				EventSession.Guard(owner, () => handler(value));
			};
			add(wrapped);
			_session.AddUndo(() => remove(wrapped));
		}

		/// <summary>The same for an event with two arguments.</summary>
		public void On<T1, T2>(Action<Action<T1, T2>> add, Action<Action<T1, T2>> remove, Action<T1, T2> handler) {
			string owner = Event.Key;
			Action<T1, T2> wrapped = (a, b) => {
				if (_session.Disposed) return;
				EventSession.Guard(owner, () => handler(a, b));
			};
			add(wrapped);
			_session.AddUndo(() => remove(wrapped));
		}

		/// <summary>The same for an event with no argument.</summary>
		public void On(Action<Action> add, Action<Action> remove, Action handler) {
			string owner = Event.Key;
			Action wrapped = () => {
				if (_session.Disposed) return;
				EventSession.Guard(owner, handler);
			};
			add(wrapped);
			_session.AddUndo(() => remove(wrapped));
		}

		/// <summary>Look at the game every so many seconds, for what it raises no event for.</summary>
		public void Every(double seconds, Action poll) => _session.AddPoll(Event.Key, seconds, poll);

		/// <summary>Run once on the next frame: after the game has finished what it was doing when
		/// it raised the event.</summary>
		public void Defer(Action action) => _session.Defer(Event.Key, action);

		/// <summary>Undo something when the run ends (a listener added another way).</summary>
		public void OnEnd(Action undo) => _session.AddUndo(undo);

		/// <summary>Announce: queued speech and a history line. <paramref name="text"/> is already
		/// localized. <paramref name="place"/> is the tile the history can jump to.
		/// <paramref name="detail"/> is kept in the history only. Answers the line as it now waits to
		/// be spoken, or null when it was dropped.</summary>
		public EventLine Say(string text, Vector2Int? place = null, string detail = null)
			=> Raise(Event, text, place, detail, silent: false, unrecorded: false);

		/// <summary>Keep a line in the history without speaking it.</summary>
		public EventLine Keep(string text, Vector2Int? place = null, string detail = null)
			=> Raise(Event, text, place, detail, silent: true, unrecorded: false);

		/// <summary>Announce under another event's switch: for a source that carries several
		/// events.</summary>
		public EventLine SayAs(EventDef def, string text, Vector2Int? place = null, string detail = null)
			=> Raise(def, text, place, detail, silent: false, unrecorded: false);

		private EventLine Raise(EventDef def, string text, Vector2Int? place, string detail, bool silent, bool unrecorded) {
			if (_session.Disposed || string.IsNullOrEmpty(text)) return null;
			if (Starting) return null;
			var line = new EventLine(def, text) {
				Detail = detail,
				Place = place == null ? (EventPlace?)null : new EventPlace(place.Value.x, place.Value.y),
				Silent = silent,
				Unrecorded = unrecorded,
			};
			return GameEvents.Raise(line) ? line : null;
		}
	}
}
