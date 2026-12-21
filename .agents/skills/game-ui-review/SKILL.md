---
name: game-ui-review
description: Review Eternal Wars screens, HUDs, menus and editor controls for visual hierarchy, compact icons, accessibility and keyboard or controller usability. Use for design critique and UI regression review.
---
# Review a game screen

Read [compact controls](../../../docs/design/presentation/controls-and-navigation.md#compact-controls) and the affected screen section. Use the [review examples](../../../docs/papers/game-ui-review-2026-12-20.md) for context. Identify the player's immediate decision, needed comparisons and primary action. Use godot-playtest to obtain missing frames. With supplied stills, distinguish visible issues from interactions needing a run.

1. Inspect at play size before hover. Identify action and target from each silhouette. Check neighboring lookalikes, selected and disabled states, grouping, spacing, borders and the map area obscured. Test the smallest supported layout and a larger one with crowded content.
2. Hover and focus each changed control. Check name, shortcut and disabled reason where available. Remove redundant wording. Improve ambiguous art first. Reserve permanent labels for detail or simultaneous comparisons. Exclusive choices use grouped pressed buttons.
3. Walk the task with mouse, keyboard and controller where supported. Check initial focus, traversal across groups, scroll into view, confirm, cancel, dismissal and focus return. Verify the next input reaches the underlying screen exactly once. Check legibility against bright and dark scenes and cues beyond colour alone.
4. Compare the same action on related screens, such as hero and exchange, or game and editor. Check for hidden information during handover and modal transitions.

Report findings by player impact. Use blocker for an unreachable task, major for misleading feedback or likely wrong actions and minor for isolated friction. Include screen, resolution, input, frame link, observed problem, consequence, smallest correction and a retest. List checked flows and evidence gaps even with no findings. Keep a review request read-only unless fixes were requested.
