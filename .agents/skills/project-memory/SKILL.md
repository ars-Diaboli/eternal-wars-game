---
name: project-memory
description: Maintain Eternal Wars ADRs, decision indexes, roadmap, owner questions and active handoff for substantial changes. Audit memory links and reconcile documentation drift.
---
# Project memory

Start at [memory-bank/README.md](../../../memory-bank/README.md). Check the working diff for concurrent edits. Classify the decision under ADR-671. Skip decision creation for routine fixes. Look up the owning doc and existing decision before assigning a number.

Use [targeted lookup](../../../memory-bank/README.md#targeted-lookup) and the [integration protocol](../../../docs/technical/agent-workflows.md#parallel-work-and-handoffs) for shared changes.

1. For owner notes, separate agreed decisions from unresolved intent. Preserve an unresolved proposal and its stable ID in open-questions.md. Move answered anchors to Answered. Remove a processed idea only after its destination exists.
2. Reuse an unchanged decision. Have the integrator allocate new entries with tools/adr.ps1 new. Complete the rationale and constraints, synchronize status summaries with the entry and run tools/adr.ps1 reindex. Preserve historical bodies and old anchors.
3. Put current behavior once in the owning human doc. Link it from the roadmap and mark only delivered work complete. Keep active context to current work, actionable next checks and risks. When condensing, first move unique guidance to its owning doc and preserve outstanding work and concurrent edits.
4. Run tools/adr.ps1 check before and after. Review semantic accuracy, status wording, inherited issues and outstanding tasks manually. Compare the final diff with the original scope.
