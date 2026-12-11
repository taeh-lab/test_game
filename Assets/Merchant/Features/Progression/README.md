# Merchant progression integration

Shared scene: `Assets/Merchant/Scenes/Shop/MerchantShop.unity`.

Upstream-derived data/UI parts are documented in THIRD_PARTY.md; LICENSE.txt retains MIT attribution. Runtime facade uses ShopFoundation services and never owns a second wallet/save file.

- NEW RUN opens preparation; INHERITANCE TREE opens editing from title; CONTINUE restores the saved run.
- Select a node, BUY LEVEL, then EQUIP. Purchase and equip are separate profile transactions.
- Rules: Data/Shop/Sheets/progression.csv. Effects: existing modifiers.csv and effects.csv. Import through Tools > Merchant > Foundation > Import CSV.
- Positions only: Data/Shop/Generated/ProgressionLayout.asset. Close/reopen the tree after editing positions. Generated rule catalog is read-only.
- Setup: Tools > Merchant > Progression > Set Up Shared Tree, in clean Edit mode. Existing linked screen is preserved.
- Current state/manual steps: Docs/PROGRESSION_STATE.md. Compilation/configuration/wiring were checked; actual Play and user-save roundtrip await manual verification.
