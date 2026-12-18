RDF ANOMALY v0.4b0l2 - STABLE FINAL RELEASE

STATUS
This is the final stable baseline. It is based on the user-tested v0.4b0l2c11 gameplay build plus the final automatic Golden Plug and Living Latex Obelisk incidents and release removal of custom RDF developer/test gizmo buttons.

LOCKED / USER-TESTED SYSTEMS
- Metallic Heart foundation, bloom/spread, regeneration and defenders.
- Defeated Heart at 1 HP, persisted 12-24h Capture/Destroy decision window.
- Living Heart Storage capture/haul flow and 20 RDF Living Latex/day output.
- Storage destruction returns the defeated Heart; recovery remains random 2-4 RimWorld hours.
- Successful Heart capture causes gradual connected-network decay over 5 RimWorld days.
- Metallic Sinkhole Furniture-derived capture behavior and approved layered/X-Ray render.
- Metallic Coating Nodes and body/face coating.
- Metallic Slime, Spider Slime and Arachne combat/integrations.
- Four Anomaly-native pure-species raids: Metallic Slime, Metallic Spider Slime, Metallic Arachne and Bloom Runner.
- Latex Mimic automatic Anomaly incident and containment/use flow.
- Bloom Runner hostile mobile capture, full hostile strip, mobile holder, Onahole state/animation and clean release conditions.
- Bloom Runner tamed/recreation use through autonomous JoyGiver and right-click interaction.
- Voluntary Bloom Runner users temporarily unequip worn apparel without map drops, then automatically re-equip the exact apparel and prior locked state.
- Bloom Runner recreation restores Recreation and, when RJW is present, Sex need.
- Bloom Runner side-view anatomy/captive/cross-section visuals remain locked to the approved c10/c11 positions and colors.
- Bloom Runner butcher products: 100 RDF_LivingLatex + 200 Latex.
- Golden Plug obsession/statue systems.
- Living Latex Obelisk activity/capture system.

AUTOMATIC ANOMALY INCIDENTS
- Metallic Slime Raid: threat level 0+, earliest day 5, base chance 1.00.
- Latex Mimic: threat level 0+, earliest day 10, base chance 0.55.
- Metallic Spider Raid: threat level 1+, earliest day 15, base chance 0.75.
- Golden Plug Arrival: threat level 1+, earliest day 25, base chance 0.25, min refire 90 days. This incident is loaded only when RJW Extension is active because the Golden Plug ThingDef lives in that integration.
- Metallic Arachne Raid: threat level 2+, earliest day 30, base chance 0.35.
- Living Latex Obelisk Arrival: threat level 2+, earliest day 40, base chance 0.25, min refire 90 days. It uses Vanilla Anomaly ObeliskBase/IncidentWorker_Obelisk skyfaller behavior.
- Bloom Runner Raid: threat level 2+, earliest day 40, minimum 650 threat points, base chance 0.22.

DEVELOPER / TEST UI
- All custom RDF DEV/Test gizmo buttons have been removed from the release UI.
- Remaining Command_Action buttons are gameplay buttons only: contained Mimic use and Golden Statue release.
- Vanilla RimWorld developer tools remain controlled by the game itself and are not part of RDF's custom release UI.

DEPENDENCIES
Hard: RimWorld - Anomaly; Harmony; Nekonomicon.Latex.
Optional integrations remain soft-loaded: RJW, RJW Onahole Extension, RJW Extension, Cumpilation and other pre-existing compatibility hooks. Biotech is optional for the Living Heart Storage Def via MayRequire.

FINAL ACCEPTANCE TESTS REPORTED PASSING
- Bloom Runner hostile capture and continued operation.
- Release on down/death and player-faction/taming conversion.
- Save/load and captive-state persistence.
- Apparel/equipment handling.
- All directional/visual checks.
- Bloom Runner raid.
- Tamed Bloom Runner recreation, Sex/Recreation gain and automatic release/re-equip.
- Bloom Runner slaughter Latex output.

The final two incident additions and developer-button cleanup received structural/config QA in this package. Historical development notes and manifests are preserved under Docs\Legacy.
