# Cinematic audio provenance

Yuna’s Japanese dialogue and three effects were generated in ElevenLabs for the Editor playtest. The stock Lily voice and the `eleven_multilingual_v2` model were used. The generator reads an external credential file at invocation time. There are no credentials in these sources. The provider returned seven audio files. The account counter did not update between the two immediate subscription reads, so actual billing is unverified. See `elevenlabs-receipt.json` for request evidence. Confirm distribution rights for the ElevenLabs Free account before public export.

The user supplied `The Last Train.mp4`, a Gemini Lyra track, 175.600 seconds, stereo AAC at 44.1 kHz. Input SHA-256: `9349f42018d5220cc3851c5adfce9e52bd52c891692ec6b37a6fe5d753ccc3b1`. The original stays in the attachment. The Unity cue is the first 52 seconds, with a 5 dB trim, a 0.3-second fade in and a three-second tail fade. Runtime music starts as the final door opens, after the Japanese line.

## Homecoming footsteps

Run `heel_steps.py` with the path to the original private credential file only for a deliberate regeneration. It skips existing MP3s. The source, requests and measured counter readings are saved here. No credential belongs in the project. ElevenLabs returned two 0.65 s requests. The account counter was unchanged immediately afterward, then rose from 1,473 to 1,499 at follow-up. This is an account-level change of 26, without per-request billing.

The Unity clips use FFmpeg with `atrim=end=0.31,afade=t=out:st=0.235:d=0.075`, then linear gain 4.5 left or 0.8 right and 24 kHz mono PCM16 export. Measured peaks are −6.2 and −5.9 dBFS. The director alternates feet at each distance cue and resets to left on replay.
