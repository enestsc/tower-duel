# The Siege Atlas — design notes

## Direction

TowerDuel is a short tactical duel presented as a living field atlas. The briefing introduces one place and three readable orders. The battlefield remains the main visual subject; UI supports decisions rather than competing with combat.

- **Palette:** jade identifies friendly forces, vermilion identifies enemies, brass marks tactical actions, and parchment carries primary text on dark stone panels.
- **Type:** Georgia/Palatino/Times for display headings; Segoe UI/Arial for controls. Runtime OS font discovery falls back to Unity's skin font when needed. No font files are redistributed.
- **Composition:** aligned outer margins, a centered match timer, mirrored tower status, one central Rally action, a wide battlefield and a fixed three-card hand. The briefing uses a separate asymmetric split layout.
- **Feedback:** card silhouettes and text identify roles independently of color. Counters are printed directly on cards. Buffed units carry a brass marker. Damage numbers and attack traces come from real simulation events. Cooldown and insufficient-energy states are named.
- **Motion:** short, purposeful combat effects. Card hover lift is small. No screen shake or mandatory camera movement. The reduced-motion toggle keeps core targeting information while removing cosmetic motion and flashes.
- **Audio:** original low-volume synthesized cues, with combat cue rate limiting. M and labeled buttons toggle sound. Audio still needs listening tests on actual hardware.

## Requested design references

Reviewed on 2026-12-01:

- [UI UX Pro Max skill](https://github.com/nextlevelbuilder/ui-ux-pro-max-skill/blob/master/.claude/skills/ui-ux-pro-max/SKILL.md): applied its prioritization of legibility, semantic color, explicit state feedback, consistent spacing, and reduced-motion support to native game UI.
- [Taste skill](https://github.com/Leonxlnx/taste-skill/blob/main/skills/taste-skill/SKILL.md): adapted the emphasis on a distinct art direction, consistent typography, aligned edges, restrained interactions and showing the actual product. The atlas identity and procedural art are original to this project.

These are design references rather than runtime dependencies. No global skill installation, npm installer, remote hook, third-party code or art was added. The web-oriented HTML/CSS layouts, website copy rules and browser finish gates are not Unity tooling; no browser-gate or screenshot pass is claimed. Their principles were adapted to a native single-lane game rather than creating a website.

## Tactical loop

1. Read the opposing formation and choose a role.
2. Deploy forward for immediate pressure or behind the tower for time to gather a formation.
3. Decide whether 2 energy is better spent on Rally now or saved for reinforcements.
4. Commit reserves during the final 30-second double-energy phase.
5. Review actual combat statistics, then retry a different timing or formation.

Counter bonuses, Rally costs and AI choices are provisional balance values. Automated simulation verifies rules and state invariants; human play is needed to assess readability, pacing, enjoyment and strategy balance.

## Review still required

The real Windows player frames were captured and visually reviewed at 1280×720 on 2026-12-02; see `docs/screenshots` and `VALIDATION.md`. Review at 1920×1080, resized Game view, alternate font fallbacks, human input, sounds and both motion settings remains pending. The screenshot run was scripted and muted.
