# External source and modifications

Upstream: https://github.com/xdariko/unity-grid-skilltree-editor
Pinned revision: `03aec43320ae8b29ce8a2d0884e92fac1b59e60c`.
Copyright (c) 2026 Daria Romanko. MIT license retained verbatim in LICENSE.txt.

The original source remains under Tools/Reviews/SkillTree-Graph-b8e0090ce4b64293b0fd78ac7ea32c8c/grid-source. This module adapts 14 upstream data/UI files plus a reduced tooltip interface. The upstream-map.json report records source paths and hashes. New Merchant adapter files are identified by their composition/persistence roles.

- Namespace changed to Merchant.Features.Progression; isolated runtime assembly added.
- Nodes, cost/display models, connection geometry, UI builder, visual state handling and scroll/zoom are based on upstream.
- TMP labels replaced with existing uGUI Text. No external images, fonts, demos, dependencies or project settings imported.
- Node click selects details; BUY LEVEL and EQUIP are explicit actions. Locked/maxed nodes remain inspectable.
- Wallet and PlayerPrefs code excluded. SkillTreeRuntime is a Merchant adapter over canonical domain IDs, profile points, node ranks and atomic ShopSaveStore commits.
- Upstream effect aggregation/demo handler excluded. No direct stat writes from UI. Existing NumberRules/EffectService resolves equipped sources at new-run creation.
- UI builder is explicitly built on opening. Temporary children are deactivated before destruction; event lifetime and tooltip are adapted to the Merchant screen.
- ScrollRect base lifecycle, null-content handling and zoom bounds corrected. The runtime uses the existing new Input System.
- CSV generates rule data; a separate Layout asset stores positions. Original graph authoring editor is not imported in this first slice. Layout positions are editable in its custom Inspector.
- Domain validation additionally rejects cyclic/missing prerequisites and cost overflow. Legacy relic IDs/ownership are preserved.

The upstream percentage/growth/cost data types retained here are display models; they are not a second authority for gameplay math or payment. Merchant domain rules perform actual cost and effect evaluation. No claim of full upstream package compatibility or complete security audit is made.
