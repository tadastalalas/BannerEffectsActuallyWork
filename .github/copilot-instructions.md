BannerEffectsActuallyWork: workspace instructions. They override the global file.

- <Prefix>: BEAW (Beaw in type names). <Root> namespace and ModuleId: BannerEffectsActuallyWork.
- Logger: `Diagnostics\BeawLog.cs` (Debug / Warn / Error).
- Harmony: `Patches\BannerBearerLogicPatch.cs`, `PatchAll` in `SubModule.OnSubModuleLoad`, id `ModInfo.HarmonyId`. Harmony is also needed by the generated Bannerlord.ModuleLoader DLL.
- GitHub: https://github.com/tadastalalas/BannerEffectsActuallyWork (remote `origin`, linked in NexusDescription.txt).
- Nexus page: https://www.nexusmods.com/mountandblade2bannerlord/mods/15834 (`ModuleUrl` in the csproj, `<Url>` in SubModule.xml). NexusDescription.txt has no "What's new" section because this is the first release: add it with the next version.
- `ModSettings.Reload()` runs in `SubModule.OnGameStart` for every game type (campaign and custom battle).
- The mod saves nothing (no campaign behavior, no SyncData).
- Kept exceptions: `ShowBannersOption.All` is append-only (MCM saves the dropdown index). Gauntlet names: prefab `BEAW_BannerLabels`, brush `BEAW.BannerLabel.Text`, layer "BEAWBannerLabels".

DESIGN (agreed with the user: immersive)
- Banners stay real flags that soldiers carry, never an invisible bonus. One banner per lord, carried by one of his own men (the cloth shows the clan of the bearer's party leader).
- AI formations: the lord with the most men in the formation. The player's formations: only the captains he assigns.
- Bearer falls: no bonus until the nearest free soldier of the formation picks the banner up, or a reinforcement soldier brings a new one from his lord. A fallen lord sends none.
- In a fight somebody close grabs the banner: on foot within 8 m if enemies do not outnumber his side there, a rider within 20 m while riding past, even when outnumbered (decided 2026-12-22). A few seconds pause after a failed try.
- Outlines from 100 m on; the text fades in and grows smoothly until 50 m (half of the setting; decided 2026-12-22, no visible steps). Measured from the camera (RTS Camera).
- A soldier who fetches a banner keeps only a one-handed weapon, like the game's own bearers (decided 2026-12-22: an archer then stops shooting for the rest of the battle). Never touch the weapons of heroes, the player, or a soldier the player controls.
- A captain's banner that the game gave to his formation stays there, even when the bonus does nothing for it or the formation is tiny (decided 2026-12-22). Which lord owns which banner is the business of campaign mods: this mod works in battles only.
- A banner whose own formation has no men left (killed, or moved to another slot by the AI) goes to any formation of the team that can use it, or to the player's formation when he picks it up. While its own formation still has men, nobody else takes it, however far away they are.
- The player sees every banner: outline and text (bonus, formation, lord, reason when not working).

STATUS
- v1.5.7.0 is finished (2026-12-22): built for 1.5.7 and 1.4.8, in the user's game. He is satisfied with the behaviour.
- Last battle (2026-12-22 21:00, before the smooth text size, RBM, Reinforcement System): no WARN or ERROR. Share of fighting time with a carried banner: enemy 90%, player 52%, allied teams 48% and 35%, allied cavalry 96% and 98%. First log, old version: enemy 1%.
- Not tested in the game: see DevChangelog.md (1.4.8, siege, without RBM).
- The Nexus page exists and its link is built in. On GitHub since 2026-12-22 (branch 1.5.7). Left for the user: check the smooth text in one battle, upload the file to Nexus.
- He does not want to hear about which lord brings which banner: out of scope.
- Logs: Modules\BannerEffectsActuallyWork\logs. Formations count from 0, teams from 1.

VANILLA FACTS (read in the decompiled 1.5.7 code; the banner and captain code is the same in 1.4.8)
- NPC lords do own banners: `BannerCampaignBehavior` gives one to every adult lord outside the player's clan (new game, load, coming of age, creation; 25% chance per day if he has none). Level: ruler 3, clan leader 2, others 1. Random effect of his culture, not matched to his troops. He loses it only when the player loots it.
- They bring it into battle: `Hero.BannerItem` is `BattleEquipment[ExtraWeaponSlot]`; `Mission.DecideAgentSpawnEquipment` takes it out of the hero's weapons and `SpawnAgent` stores it as `Agent.FormationBanner`.
- A formation gets a banner only through its captain: `GeneralsAndCaptainsAssignmentLogic.OnCaptainAssignedToFormation` → `BannerBearerLogic.SetFormationBanner`. The player's side with Order of Battle: `OrderOfBattleFormationItemVM.HandleCaptainAssignment`.
- The bonus works only while a bearer is in that formation (`BannerBearerLogic.GetActiveBanner`; model `SandboxBattleBannerBearersModel`: 1 bearer per formation, at least 2 troops, never a hero). The effects are read in `SandboxAgentApplyDamageModel`, `SandboxAgentStatCalculateModel`, `SandboxBattleMoraleModel`, the same for player and AI.
- Problem 1: `AssignBestCaptainsForTeam` matches mounted heroes only with formations that are at least 10% mounted (both passes). In field battles lords ride, so AI infantry and archers usually get no captain and no banner. Captains are picked by power, a banner does not count: wanderers without one (NoblesAndWanderersInAIParties) take the place of lords on foot.
- Problem 2: the AI general (team of 50+) becomes captain of his bodyguard (at most 20 troops), so his banner, usually the best one, goes there.
- Problem 3: enemy captains and banners are set in `OnSetupTeamsOfSide`, before `SetupAIOfEnemySide` lets the tactic split the cavalry in two (`ManageFormationCounts(1, 1, 2, 1)`). The bearer stays in the old half; the other half has no banner. Tactics are chosen again every 5 s during the battle and each one regroups when it first runs, so whole formations also change slots later.
- Problem 4: a dropped banner is picked up only by troops of the same formation within 9 m (or by the player), and in practice within about 6 m and with their target more than 20 m away (`HumanAIComponent.ItemPickupTick`). `GetMissingBannerCount` counts banners on the ground as present, so reinforcements never bring a new one.
- The bonus does not need the lord or a captain: only a bearer in that formation counts. The game calls `SetFormationBanner` only when captains are assigned before the battle, never when a captain falls or changes. Seen in the log: a banner works again minutes after its lord has fallen.
- Banners on the ground never vanish: `Mission.SpawnWeaponAux` gives every dropped item a lifetime (180 s) except banners (`!weapon.IsBanner() && hasLifeTime`), and `HandleSpawnedItems` removes only items with a lifetime. Same in 1.4.8.
- A living bearer drops his banner when he panics (`BannerBearerLogic.OnAgentPanicked`) or draws a bow, crossbow, two-handed weapon or shield. A man who spawned with a shield and has none picks one up from the ground (`HasLostShield`, `DefaultItemPickupModel`), so a man who gets a banner during the battle needs `HumanAIComponent.ForceDisablePickUpForAgent()`.
- A captain who is moved to another formation loses his captaincy, his banner stays with the old formation, and nothing in the game says whose it is any more (`FindUnknownOwners`).
- `Agent.IsActive()` and `Position` read native memory through a pointer: do not ask an `Agent` that was removed long ago, remember it in `OnAgentRemoved` (caution, no crash or wrong answer seen so far).
- The player as general is moved to the General formation after deployment, so he gets no bonus himself. Accepted, not planned.
- `SetFormationBanner` during a battle pauses the new bearer's AI (`UpdateAgent` → `SetIsAIPaused(true)`) and throws for a bearer from the deployment (`_initialSpawnEquipments` is cleared in `OnDeploymentFinished`): use `Missions\BannerControllers.cs`. Even with no banner it repeats the formation's order and clears its target.
- `Mission.OnItemPickUp` can come from a worker thread (`SpawnedItemEntity.OnTickParallel2` → `StopUsingGameObjectMT`): only note it there, act in the next `OnMissionTick`.
- Gauntlet rounds every font size to whole pixels (`Text.FontSize`): scale a text smoothly with `Widget.AreaRect.SetVisualScale`, not with `Brush.FontSize`.
- `Agent.GetWeaponEntityFromEquipmentSlot` on an empty slot crashes the game: check `Agent.Banner` first.
- The description of `DecreasedRangedAttackDamage` shows the morale text (wrong text id): show the effect's name instead.

RBM (public source: github.com/Fellow93/RealisticBattleProject)
- No general's and bodyguard formation (`CanTeamHaveGeneralsFormation` is always false): problem 2 never shows in the user's logs.
- Its split-archers tactics use `ManageFormationCounts(1, 2, 2, 1)`.
- Handles soldiers who get a banner during the battle (`BannerBearerAttackGate`, `TickPatches`).
- Before every `ManageFormationCounts` it sorts all men by type into the four basic formations, except those who hold a banner (`FormationCounts.cs`). So a bearer can be left behind with a few men; the mod does not handle that. Not in the user's game: RBM switches this off when RTS Camera is loaded (`IsFormationReshufflingUnsafe`). The game's own split keeps a bearer where he is and moves him only when his whole formation is merged into another.
- Does not block our runners: it uses scripted movement only for men in deep water.

OTHER MODS IN THE USER'S LOAD ORDER (decompiled 1.5.7 code read)
- Raise your Banner: compatible, nothing to do. No Harmony patches, game models, keys or outlines. It puts its flags into `ExtraWeaponSlot` of every n-th soldier (setting per troop type, never heroes), only if the slot is empty: small ones at spawn, large ones in the first tick of the battle (reinforcements: at spawn). So it never takes our banner, and `CanCarryBanner` / `GetObstacle` skip its bearers; its settings decide how many soldiers are left for us. Its flags are not registered in `BannerBearerLogic`: no bonus, no outline. Rare: one of its bearers who lost his flag and then carries our banner can drop its "fallen flag" instead of ours when he dies.
- Reinforcement System: parties that join during the battle spawn with `SpawnTroopWithAgentBuildData`, never through the two methods we patch. They fight in a team of their own (a second ENEMY or ALLIED team in the log; parties of the player's clan join his team), where `RaiseLordBanners` gives them their lords' banners: "raised", not "brought". The game's own reinforcements still use the patched methods.
- Raise your Torch: compatible, nothing to do. Only between 20:00 and 04:00. Same scheme as Raise your Banner: torches go into an empty `ExtraWeaponSlot`, so our checks skip its bearers and it never takes our banner; its pick-up and drop handlers ignore everything that is not its own torch.
