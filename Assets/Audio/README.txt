# Audio — procedural, no audio files
All sounds in Royal Candy are generated at runtime by
`Assets/Scripts/AudioManager.cs` (sine tones for clicks, swaps, matches,
win/lose, plus a gentle royal arpeggio as background music).
No audio files are shipped, so there are no broken references.
If you want real music/SFX later, drop .wav/.mp3 files in this folder and
wire them into AudioManager.
