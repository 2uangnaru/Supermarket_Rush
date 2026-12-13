# Game Feel V2 — review IDs and integration

Source-only mobile presentation; no approved final art or audio has been imported. No rule or fixture changes. Goal counters now have semantic anchors per item. ANIM_12 flies exactly the credited goal items (including player-owned rival cascades), never surplus or stolen items. Flight and removal run concurrently for max(removal, collect), no separate wait; reduced motion disables flight. Reusable view pool, resets on layout change/undo/load. Hands approach, hold and retreat. The player hand starts from the left and the first-wave square can add a second from the right. Rival hands align to their groceries and carry them off. Multi-item grabs use both sides. Rival misses use the snapshot, sound and avatar reaction. The rival hand appears for successful grabs. Simple tween, not final authored hand rig or character clip. SafeArea horizontal clamp, no input interception.

| ID | Location / behavior |
|---|---|
| GOAL_ITEM_01 through GOAL_ITEM_06 | Shopping List counter/flight endpoint for corresponding item |
| FX_01 | pooled item-flight overlay within SafeArea |
| FX_02 | reserved match pulse ID, dedicated VFX not implemented |
| HAND_03 | second player hand; uses HAND_01 sprite fallback |
| ANIM_12 | credited flight to specific goal, 250 ms default |
| SFX_01 | swap |
| SFX_02 | invalid swap |
| SFX_03 | line match |
| SFX_04 | square match |
| SFX_05 | rival grab |
| SFX_06 | rival miss |
| SFX_07 | combo/fever |
| SFX_08 | victory |
| SFX_09 | loss |

Import AudioClip into Assets/Resources/Audio/<ID>.wav (or other supported clip extension). Missing clip = silence. Inspector enableSound and sfxVolume control playback. enableHaptics defaults false; optional generic Handheld.Vibrate on Android/iOS for selected major reactions, once per turn; fine-grained native haptics pending. No sound asset supplied yet. Preserve existing IDs. HAND_03 sprite optional in Visuals. Reduced motion skips board tween and hand/flight; sound independent. Exact credit and routing tested via standalone C#; Unity rendering, audio latency, vibration, actual mobile device behavior not verified. Next: production art/character clips, VFX, settings/level flow and device QA.
