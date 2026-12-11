# The Last Train cinematic pass implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox syntax.

**Goal:** Prove an Editor-playable cinematic pass that deepens the existing four encounters and ends with the player's decision to reach out.

**Architecture:** Extend the existing LastTrain state machine, serialized scene authoring and Play Mode smoke test. Keep generated source files separate and connect only validated assets through the existing authoring workflow.

**Tech Stack:** Unity 6000.3.23f1, URP, uGUI, Blender, Tripo Studio, Antigravity Nano Banana 3, ElevenLabs, FigCraft CLI.

**Spec:** [Cinematic pass design](../specs/2026-12-12-cinematic-pass-design.md)

## Gates

- [ ] G0. Check the working project against commit `90972c5` and retain the completed baseline test. Keep the user's Editor session outside automation unless starting a playtest.
- [ ] G1. Review neutral isolated Yuna references against the supplied original. Submit one Tripo multiview model with named input slots and a stable job key. Inspect topology, UVs, likeness and materials before rigging or texturing. Stay within 600 Studio credits. Yuna keeps the silver ponytail, lavender knit, slit skirt, stockings, and buckled heels. Record the budget, provider and accepted asset. Keep the existing rig until skinning and movement pass.
- [ ] G2. Add a failing smoke assertion for the missing serialized exterior material. Capture the returned material asset, author two passing layers, integrate travel over time, and verify that a second authoring run keeps the shader. Camera moves and a forward marker stay inside the current collision layout.
- [ ] G3. In Play Mode, assert that the final door opens one waiting phone prompt and stays there until a separate interaction. Timestamp the cinematic from that decision. At departure, verify player movement into the light and a single completion. Text spans Awakening confusion, Familiarity warmth, Denial regret, Acceptance hope. Mother's situation stays ambiguous.
- [ ] G4. Author an editable FigCraft document and import the choices into live Unity controls. Use Japanese dialogue and English subtitles, preserve reduced motion, and establish keyboard, mouse and controller focus. Mix narrative speech above rail and chime audio and keep the user-generated Lyra BGM slot editable. Test silence during Denial and make voice stop on chapter changes and replay.
- [ ] G5. Run the complete Editor smoke test, record real screenshot states, then commission Gemini 4 Neon medium for independent player QA. Distinguish direct play, automation and code review.
- [ ] G6. Produce Editor milestone and updated QA, asset ledger and worklog. Treat unresolved asset rights, player reachability, absent audio, and untested platform conditions as reportable gaps.

## Review focus

- Existing serialized exterior material when the authoring script is invoked again.
- E held across the final-door transition, wrong button focus, and restart from the final scene.
- Muted audio and voice clips missing or longer than their expected shot.
- Window motion restarted for replay and continuous at phase speed shifts.
- Heel contact, idle silhouette, face framing, phone fit, and foreground poles from the actual final camera.
