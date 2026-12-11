"""Export Yuna's Editor preview lines and sound effects. Reads the API key from the supplied file."""
import argparse
import json
import re
import urllib.error
import urllib.request
from pathlib import Path

VOICE_ID = "pFZP5JQG7iQjIQuC4Bku"
MODEL_ID = "eleven_multilingual_v2"
VOICE_LINES = {
    "YunaAwakening": "帰るつもりだった。",
    "YunaFamiliarity": "いつも先に着いてたね。",
    "YunaDenial": "まだ時間があると思ってた。",
    "YunaAcceptance": "帰ったら、会いたい人に電話してみる。",
}
SOUNDS = {
    "RailNight": ("An uninterrupted distant rail rumble heard inside an empty Japanese commuter carriage at midnight, with soft, irregular muted track joints and low cabin resonance. Consistent level, mechanical texture, seamless loop.", 9),
    "MemoryChime": ("Two delicate train annunciator chime notes: short soft higher glass tone, a tiny pause, lower warmer glass tone with a gentle decay. Quiet and intimate. Clean isolated sound on silence.", 2.1),
    "FinalDoor": ("An indoor commuter train sliding vestibule door opens gently: soft brushed metal latch, gliding roller hum, restrained soft mechanical stop. Clean isolated sound on silence.", 2.4),
}

def request(api_key, path, payload=None):
    data = json.dumps(payload).encode() if payload is not None else None
    headers = {"xi-api-key": api_key, "Content-Type": "application/json"}
    with urllib.request.urlopen(
        urllib.request.Request("https://api.elevenlabs.io" + path, data=data, headers=headers),
        timeout=60,
    ) as response:
        return response.read(), response.headers.get("request-id")

def export(api_key, folder, name, endpoint, payload):
    output = folder / f"{name}.mp3"
    if output.is_file():
        return {"name": name, "status": "existing"}
    try:
        audio, request_id = request(api_key, endpoint, payload)
    except urllib.error.HTTPError as error:
        try:
            detail = json.loads(error.read()).get("detail", {})
            if isinstance(detail, dict):
                detail = detail.get("status", "")
        except (UnicodeDecodeError, ValueError):
            detail = None
        return {"name": name, "status": f"HTTP {error.code}", "reason": detail}
    output.write_bytes(audio)
    return {"name": name, "status": "generated", "request_id": request_id, "bytes": len(audio)}

def main():
    args = argparse.ArgumentParser()
    args.add_argument("credential_file", type=Path)
    args.add_argument("output_folder", type=Path)
    args.add_argument("receipt_file", type=Path)
    parsed = args.parse_args()
    key, = set(re.findall(r"(?<![\w-])sk_[A-Za-z0-9]{28,}(?![\w-])", parsed.credential_file.read_text()))
    parsed.output_folder.mkdir(parents=True, exist_ok=True)
    def balance():
        return json.loads(request(key, "/v1/user/subscription")[0]).get("character_count")
    before = balance()
    results = []
    for name, line in VOICE_LINES.items():
        results.append(export(key, parsed.output_folder, name,
            f"/v1/text-to-speech/{VOICE_ID}?output_format=mp3_44100_96", {
                "text": line, "language_code": "ja", "model_id": MODEL_ID,
                "voice_settings": {"stability": 0.61, "similarity_boost": 0.67, "style": 0.16, "speed": 0.91},
            }))
    for name, (prompt, seconds) in SOUNDS.items():
        results.append(export(key, parsed.output_folder, name,
            "/v1/sound-generation?output_format=mp3_44100_96", {
                "text": prompt, "duration_seconds": seconds,
                "prompt_influence": 0.45, "loop": name == "RailNight",
            }))
    after = balance()
    receipt = {"voice": "Lily (stock)", "voice_id": VOICE_ID, "model": MODEL_ID,
               "account_credit_count_before": before, "account_credit_count_after": after,
               "measured_account_credit_delta": after - before, "results": results}
    parsed.receipt_file.write_text(json.dumps(receipt, ensure_ascii=False, indent=2) + "\n")
    print(json.dumps(receipt, ensure_ascii=False))

if __name__ == "__main__":
    main()
