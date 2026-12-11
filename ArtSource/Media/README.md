# Original local media source and provenance

## Provenance

All assets in this folder were synthesized locally on 2026-12-12. No external AI service,
paid API, scraped sample, licensed music library, or third-party recording was used.
The Python source is original and deterministic under NumPy/Pillow seeds.

## Runtime outputs

- `../../Assets/_Game/Art/Memory/Photo.png`
- `../../Assets/_Game/Audio/Train.wav`
- `../../Assets/_Game/Audio/Footstep.wav`
- `../../Assets/_Game/Audio/Door.wav`
- `../../Assets/_Game/Audio/Click.wav`
- `../../Assets/_Game/Audio/Sunrise.wav`

`generate_media.py` is the editable source. It regenerates every output. The PNG is
512 px and uses only procedural Pillow shapes and gradients. The WAV files are mono,
16-bit PCM at 22050 Hz with normalized peaks below 0.83 and short edge fades.

## Audio intent

- `Train`: seamless 8-second low train rumble and rail texture.
- `Footstep`: two soft, damped footfalls.
- `Door`: restrained roller, latch, and close.
- `Click`: short UI/interaction confirmation.
- `Sunrise`: original gentle felt-piano-style motif and warm bed, ending into silence.

## Measured output

| Asset | Format | Duration | Peak | RMS | Size |
|---|---|---:|---:|---:|---:|
| Train.wav | Mono PCM16, 22050 Hz | 8.000 s | 0.8200 | 0.3063 | 352844 bytes |
| Footstep.wav | Mono PCM16, 22050 Hz | 0.620 s | 0.8200 | 0.1077 | 27386 bytes |
| Door.wav | Mono PCM16, 22050 Hz | 1.280 s | 0.8200 | 0.2019 | 56492 bytes |
| Click.wav | Mono PCM16, 22050 Hz | 0.200 s | 0.8200 | 0.1359 | 8864 bytes |
| Sunrise.wav | Mono PCM16, 22050 Hz | 8.000 s | 0.8200 | 0.2271 | 352844 bytes |
| Photo.png | RGB | 512 x 512 px | - | - | 194273 bytes |
