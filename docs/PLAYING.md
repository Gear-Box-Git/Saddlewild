# Playing Saddlewild

Unzip the folder anywhere and start `Saddlewild.exe`. Nothing is installed. The game is not signed, so Windows may ask before the first start: choose "More info", then "Run anyway".

It needs 64-bit Windows 10 or later and a graphics card that supports Vulkan or DirectX 12.

| Action | Pad | Keyboard and mouse |
|---|---|---|
| Move, look | Left stick, right stick | WASD, mouse |
| Jump | A | Space |
| Attack | X | Left button |
| Brace | Y | Right button |
| Whirl (leap off while riding) | B | Q |
| Quake | RB | E |
| Rally | RT | R |
| Dodge (charge while riding) | LB | Shift |
| Whirl while riding | LT | F |
| Whistle, or step off when slow | D-pad up | V |
| Pick, open, offer food | Tap D-pad down | G |
| Potion | Hold D-pad down | 1 |
| Pause, options | Start | Esc |

Keys can be changed in `controls.json`, in `%APPDATA%\Godot\app_userdata\Saddlewild`. For example: `{"Skill2": "C", "Potion": "T"}`.

## With friends

Up to four can play in one world. One person pauses and chooses "Let friends join". The others pause, type that person's address and choose "Join". On one home network the address looks like 192.168.1.20. Over the internet, the host's router must pass UDP port 28001 to their computer. Only let in people you trust: anyone who has the address can join while the world is open.

If a friend falls, stand beside them and hold the use button to help them up. Creatures have more health when there are more of you.

You bring your own character: what you earn in a friend's world comes home with you, and so do the quests you finish there.

Windows may ask whether to allow the game on your network the first time.
