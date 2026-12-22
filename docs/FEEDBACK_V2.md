# Game Feel V2 — review IDs and integration

Source-only mobile presentation; no rule or fixture changes. Goal counters have semantic anchors per item. ANIM_12 flies exactly the credited goal items (including player-owned rival cascades), never surplus or stolen items. Flight and removal run concurrently for max(removal, collect), no separate wait; reduced motion disables flight. Reusable view pool, resets on layout change/undo/load. Player matches and cascades use match FX and item flights. Rival hands approach, hold and retreat, aligning to their groceries and carrying them off. Multi-item grabs use both sides. Rival misses use the snapshot, sound and avatar reaction. The rival hand appears for successful grabs. SafeArea horizontal clamp, no input interception.

| ID | Location / behavior |
|---|---|
| GOAL_ITEM_01 through GOAL_ITEM_06 | Shopping List counter/flight endpoint for corresponding item |
| GOAL_ITEM_07 through GOAL_ITEM_12 | Fresh Market (22/12/2026): same slot for grapes, carrot, fish, chicken drumstick, banana, broccoli |
| FX_01 | pooled item-flight overlay within SafeArea |
| FX_02 | reserved match pulse ID, dedicated VFX not implemented |
| HAND_03 | ID bàn tay Player thứ hai, giữ cho asset cũ. Đã ngừng hiển thị từ 18/12/2026. |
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
