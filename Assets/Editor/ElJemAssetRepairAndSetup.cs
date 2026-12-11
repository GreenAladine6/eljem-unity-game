using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using ElJem.Characters.Data;
using ElJem.Characters.Dialogue;
using ElJem.Characters.Interaction;
using ElJem.Characters.NPC;
using ElJem.Characters.Timeline;

namespace ElJem.Editor
{
    public static class ElJemAssetRepairAndSetup
    {
        private struct LineSpec
        {
            public DialogueSpeakerType SpeakerType;
            public string Speaker;
            public string Text;
            public string Trigger;
            public string VoiceKey;
            public bool ConcludesFlashback;

            public LineSpec(string speaker, string text, string trigger, bool concludes = false, string voiceKey = null, DialogueSpeakerType speakerType = DialogueSpeakerType.Npc)
            {
                SpeakerType = speakerType;
                Speaker = speaker;
                Text = text;
                Trigger = trigger;
                ConcludesFlashback = concludes;
                VoiceKey = voiceKey;
            }
        }

        [MenuItem("El Jem/Repair Data Assets, Wire NPCs & Build Catalog")]
        public static void RepairAndSetupAll()
        {
            // 1. Historical artifacts
            UpsertArtifact(
                "Assets/Data/HistoricalObjects/Artifact_ClaySeal.asset",
                "ARTIFACT_CLAY_SEAL",
                "Clay Amphora Seal",
                "c. 220-240 AD",
                "A fired clay seal stamped with an olive branch above three sea waves. Olive oil exports funded the rise of Thysdrus and its great amphitheatre.",
                "Thysdrus — 238 AD",
                "Olive oil merchants & amphora trade at the amphitheatre",
                "FlashbackSpawn_Market",
                10f,
                true);

            UpsertArtifact(
                "Assets/Data/HistoricalObjects/Artifact_MosaicFragment.asset",
                "ARTIFACT_MOSAIC_FRAGMENT",
                "Beast Hunt Mosaic Fragment",
                "c. 230 AD",
                "Fine polychrome tesserae depicting a North African lion in motion — commemorating the venationes staged on the arena sand.",
                "Thysdrus — 238 AD",
                "Mosaic workshops & wild beast spectacles of the arena",
                "FlashbackSpawn_Craftsman",
                10f,
                true);

            UpsertArtifact(
                "Assets/Data/HistoricalObjects/Artifact_RomanCoin.asset",
                "ARTIFACT_ROMAN_COIN",
                "Roman Sestertius of Gordian I",
                "238 AD",
                "A bronze sestertius bearing the profile of Emperor Gordian I, acclaimed Emperor at Thysdrus in 238 AD when the city stood at its height.",
                "Thysdrus — 238 AD",
                "The amphitheatre during the Gordian era",
                "FlashbackSpawn_Forum",
                10f,
                true);

            // 2. Character Identities
            CharacterIdentityData idGuide = UpsertIdentity(
                "Assets/Data/Characters/NPC_LocalGuide_Data.asset",
                "NPC_LOCAL_GUIDE", "Hassan Bouazizi", "Heritage Site Guide",
                HistoricalPeriod.Modern2026,
                "Seventh-generation resident of El Jem who guides visitors from the entrance through the galleries and cavea.",
                NPCIdleBehavior.StandingIdle);

            CharacterIdentityData idArchM = UpsertIdentity(
                "Assets/Data/Characters/NPC_MaleArchaeologist_Data.asset",
                "NPC_ARCHAEOLOGIST_M", "Dr. Karim Mansour", "Field Archaeologist",
                HistoricalPeriod.Modern2026,
                "Lead excavator documenting structural masonry and Roman finds around the amphitheatre.",
                NPCIdleBehavior.InspectingOrWorking);

            CharacterIdentityData idArchF = UpsertIdentity(
                "Assets/Data/Characters/NPC_FemaleArchaeologist_Data.asset",
                "NPC_ARCHAEOLOGIST_F", "Dr. Nadia Ben Ali", "Lead Archaeologist",
                HistoricalPeriod.Modern2026,
                "Specialist in North African Roman architecture and the subterranean hypogeum lift shafts.",
                NPCIdleBehavior.InspectingOrWorking);

            CharacterIdentityData idResearcher = UpsertIdentity(
                "Assets/Data/Characters/NPC_MuseumResearcher_Data.asset",
                "NPC_MUSEUM_RESEARCHER", "Prof. Salma Gharbi", "Epigrapher & Historian",
                HistoricalPeriod.Modern2026,
                "Researches inscriptions, social hierarchy in the cavea, and spectator tokens from Thysdrus.",
                NPCIdleBehavior.Observing);

            CharacterIdentityData idCaveaElder = UpsertIdentity(
                "Assets/Data/Characters/NPC_Mod_CaveaElder_Data.asset",
                "NPC_MOD_CAVEA_ELDER", "Hajj Amor Khelifi", "Elder Custodian & Storyteller",
                HistoricalPeriod.Modern2026,
                "An older El Jem custodian standing in the reconstructed cavea who brings the ancient Roman spectacles to life.",
                NPCIdleBehavior.Observing);

            CharacterIdentityData idUndergroundGuide = UpsertIdentity(
                "Assets/Data/Characters/NPC_Mod_UndergroundGuide_Data.asset",
                "NPC_MOD_UNDERGROUND_GUIDE", "Dr. Tarek Jaziri", "Subterranean Excavations Lead",
                HistoricalPeriod.Modern2026,
                "Archaeologist documenting the two intersecting subterranean galleries and vaulted cells beneath the arena floor.",
                NPCIdleBehavior.InspectingOrWorking);

            CharacterIdentityData idVisitorF = UpsertIdentity(
                "Assets/Data/Characters/NPC_Mod_Visitor_Female.asset",
                "NPC_MOD_VISITOR_F", "Amira Trabelsi", "Museum Docent",
                HistoricalPeriod.Modern2026,
                "Cultural heritage guide sharing how Thysdrus mosaics preserve the memory of Roman games and civic life.",
                NPCIdleBehavior.Observing);

            CharacterIdentityData idVisitorM = UpsertIdentity(
                "Assets/Data/Characters/NPC_Mod_Visitor_Male.asset",
                "NPC_MOD_VISITOR_M", "Karim Ben Salah", "Architectural Photographer",
                HistoricalPeriod.Modern2026,
                "Documents the surviving 36-metre southern facade and how light passes through the three-tiered limestone arcades.",
                NPCIdleBehavior.Observing);

            CharacterIdentityData idRomCraftsman = UpsertIdentity(
                "Assets/Data/Characters/NPC_RomCraftsman_Data.asset",
                "NPC_ROM_CRAFTSMAN", "Marcus Flavius", "Mosaic Craftsman",
                HistoricalPeriod.Roman238AD,
                "Artisan commissioned to capture gladiators and North African lions in stone tesserae.",
                NPCIdleBehavior.InspectingOrWorking);

            CharacterIdentityData idRomMerchant = UpsertIdentity(
                "Assets/Data/Characters/NPC_RomMerchant_Data.asset",
                "NPC_ROM_MERCHANT", "Lucius Sempronius", "Amphitheatre Vendor",
                HistoricalPeriod.Roman238AD,
                "Sells spiced wine, figs, and terracotta lamps to spectators entering the galleries.",
                NPCIdleBehavior.StandingIdle);

            CharacterIdentityData idRomGuard = UpsertIdentity(
                "Assets/Data/Characters/NPC_Rom_Guard_Data.asset",
                "NPC_ROM_GUARD", "Centurion Valerius", "Arena Guard",
                HistoricalPeriod.Roman238AD,
                "Armed guard maintaining order along the podium wall and beast gates.",
                NPCIdleBehavior.StandingIdle);

            CharacterIdentityData idRomElder = AssetDatabase.LoadAssetAtPath<CharacterIdentityData>("Assets/Data/Characters/NPC_Rom_ElderCitizen.asset");
            CharacterIdentityData idRomCitizenM = AssetDatabase.LoadAssetAtPath<CharacterIdentityData>("Assets/Data/Characters/NPC_Rom_MaleCitizen.asset");
            CharacterIdentityData idRomCitizenF1 = AssetDatabase.LoadAssetAtPath<CharacterIdentityData>("Assets/Data/Characters/NPC_Rom_FemaleCitizen_1.asset");
            CharacterIdentityData idRomCitizenF2 = AssetDatabase.LoadAssetAtPath<CharacterIdentityData>("Assets/Data/Characters/NPC_Rom_FemaleCitizen_2.asset");
            CharacterIdentityData idRomWorker = AssetDatabase.LoadAssetAtPath<CharacterIdentityData>("Assets/Data/Characters/NPC_Rom_AmphitheatreWorker.asset");
            CharacterIdentityData idRomPorter = AssetDatabase.LoadAssetAtPath<CharacterIdentityData>("Assets/Data/Characters/NPC_Rom_PorterWorker.asset");

            // 3. Dialogues — Rich documentary storytelling at each historical location
            DialogueData dlgGuide = UpsertDialogue(
                "Assets/Data/Dialogue/DLG_LOCALGUIDE_01.asset", "DLG_LOCALGUIDE_01", HistoricalPeriod.Modern2026,
                "Explore the piers, galleries, underground hypogeum, and climb to Hajj Amor in the northern cavea when you are ready.",
                new LineSpec("Hassan Bouazizi", "Ahlan wa sahlan! Welcome to the Amphitheatre of El Jem — known in Roman antiquity as Thysdrus.", "Wave"),
                new LineSpec("Hassan Bouazizi", "Built in the first half of the third century AD, around 238 AD, this elliptical monument spans roughly 148 by 122 metres and rises nearly 36 metres high.", "Point"),
                new LineSpec("Explorer (You)", "Thirty-five thousand spectators? What made Thysdrus wealthy enough to build on this scale?", "Talk", false, "MP_GUIDE_Q1", DialogueSpeakerType.MainPlayer),
                new LineSpec("Hassan Bouazizi", "Thysdrus grew prosperous from vast olive-oil estates across central Tunisia. Its civic elites financed this amphitheatre for an estimated 30,000 to 35,000 spectators.", "Talk"),
                new LineSpec("Hassan Bouazizi", "Walk freely through the ruins, speak with our researchers at each landmark, press [Tab] to review your Field Journal, and climb up to Hajj Amor in the Cavea whenever you wish.", "Wave"));

            DialogueData dlgArchM = UpsertDialogue(
                "Assets/Data/Dialogue/DLG_ARCHAEOLOGIST_M_01.asset", "DLG_ARCHAEOLOGIST_M_01", HistoricalPeriod.Modern2026,
                "Notice the tooling marks on the limestone blocks and inspect the clay amphora seal nearby.",
                new LineSpec("Dr. Karim Mansour", "Look closely at these weathered western piers. Unlike Rome's Colosseum, El Jem was built primarily from local calcareous sandstone — a warm shell-limestone quarried near coastal Salakta.", "Point"),
                new LineSpec("Dr. Karim Mansour", "Roman masons laid massive ashlar blocks in tight courses without thick mortar joints, relying on precision dressing and weight for stability.", "Talk"),
                new LineSpec("Dr. Karim Mansour", "Because this stone is softer than travertine, wind erosion, stone reuse, and historical cannon breaches in the 17th century stripped away much of the western side.", "LookAround"),
                new LineSpec("Dr. Karim Mansour", "Modern UNESCO conservation focuses on stabilizing these exposed piers and protecting ancient masonry from moisture. Also examine the Roman artifacts placed along your route!", "Point"));

            DialogueData dlgArchF = UpsertDialogue(
                "Assets/Data/Dialogue/DLG_ARCHAEOLOGIST_F_01.asset", "DLG_ARCHAEOLOGIST_F_01", HistoricalPeriod.Modern2026,
                "Once you return from the Cavea flashback, step onto the central arena sand to begin the reconstruction.",
                new LineSpec("Dr. Nadia Ben Ali", "You are standing at the edge of the central arena — measuring roughly 65 metres long by 39 metres wide, surrounded by a 3.5-metre podium wall to shield spectators.", "Point"),
                new LineSpec("Dr. Nadia Ben Ali", "In antiquity, a timber deck covered with clean sand — 'harena' in Latin — hid the subterranean service passages beneath your feet.", "Talk"),
                new LineSpec("Dr. Nadia Ben Ali", "Later, when you descend from the cavea to experience the gladiator-versus-lion contest, remember it is a representative educational reconstruction of Roman venationes — wild beast spectacles — rather than a documented match fought here at El Jem.", "LookAround"));

            DialogueData dlgResearcher = UpsertDialogue(
                "Assets/Data/Dialogue/DLG_RESEARCHER_01.asset", "DLG_RESEARCHER_01", HistoricalPeriod.Modern2026,
                "Follow the vaulted annular galleries to feel how Roman crowd engineering worked.",
                new LineSpec("Prof. Salma Gharbi", "Step inside these southern arched bays. El Jem's exterior ring consists of 64 bays across three superimposed arcaded storeys, framed by Corinthian and Composite half-columns.", "Point"),
                new LineSpec("Prof. Salma Gharbi", "Behind this outer facade, vaulted annular corridors and radial staircases — called vomitoria — distributed tens of thousands of visitors smoothly to their tiers.", "Talk"),
                new LineSpec("Prof. Salma Gharbi", "That radial circulation kept spectators separated from the subterranean workers and animal handlers operating underneath the arena.", "LookAround"));

            DialogueData dlgUnderground = UpsertDialogue(
                "Assets/Data/Dialogue/DLG_UNDERGROUND_GUIDE_01.asset", "DLG_UNDERGROUND_GUIDE_01", HistoricalPeriod.Modern2026,
                "Look into the vaulted side chambers along this central gallery — daylight barely reached down here during the games.",
                new LineSpec("Dr. Tarek Jaziri", "Welcome beneath the arena! You have walked nearly four metres below the ancient sand level into El Jem's cross-shaped hypogeum.", "Wave"),
                new LineSpec("Dr. Tarek Jaziri", "These two intersecting vaulted galleries and their flanking stone rooms are authentic surviving features of the 3rd-century monument.", "Point"),
                new LineSpec("Dr. Tarek Jaziri", "In Roman amphitheatre practice generally, subterranean corridors held scenery, props, performers, and caged beasts, which could be brought up to the arena deck using ramps or rope-and-capstan wooden lifts — though El Jem's timber machinery itself has not survived.", "Talk"));

            DialogueData dlgVisitorF = UpsertDialogue(
                "Assets/Data/Dialogue/DLG_VISITOR_F_01.asset", "DLG_VISITOR_F_01", HistoricalPeriod.Modern2026,
                "Check the nearby mosaic fragment — it captures the artistry of 3rd-century Thysdrus.",
                new LineSpec("Amira Trabelsi", "Beyond the stone amphitheatre itself, archaeologists uncovered extraordinary polychrome floor mosaics in the wealthy Roman houses of Thysdrus.", "Wave"),
                new LineSpec("Amira Trabelsi", "Many of those mosaics — now displayed in the El Jem Museum — vividly depict North African lions, leopards, and arena performers, showing how deeply spectacles shaped local civic pride.", "Point"));

            DialogueData dlgVisitorM = UpsertDialogue(
                "Assets/Data/Dialogue/DLG_VISITOR_M_01.asset", "DLG_VISITOR_M_01", HistoricalPeriod.Modern2026,
                "Look south toward the three-storey elevation — the golden limestone glows in Tunisian afternoon light.",
                new LineSpec("Karim Ben Salah", "This inner view shows El Jem's dramatic contrast: ruined piers on the west, yet nearly 36 metres of three-tiered arcades still standing on the southern curve.", "LookAround"),
                new LineSpec("Karim Ben Salah", "Inscribed as a UNESCO World Heritage Site in 1979, it remains the largest Roman amphitheatre standing in North Africa.", "Talk"));

            DialogueData dlgCaveaElder = UpsertDialogue(
                "Assets/Data/Dialogue/DLG_CAVEA_ELDER_01.asset", "DLG_CAVEA_ELDER_01", HistoricalPeriod.Modern2026,
                "Walk down the limestone stairway onto the arena floor below when you are ready for the historical reconstruction.",
                new LineSpec("Hajj Amor Khelifi", "Come, stand beside me on the rebuilt cavea tiers and look out across the ellipse of Thysdrus.", "Wave"),
                new LineSpec("Explorer (You)", "The view across the entire monument is extraordinary. What was it like when the tiers were full?", "Talk", false, "MP_CAVEA_Q1", DialogueSpeakerType.MainPlayer),
                new LineSpec("Hajj Amor Khelifi", "In the third century, some thirty thousand spectators filled these sloped stone seats. Across the Roman world, seating mirrored civic rank — magistrates near the podium wall, ordinary townsfolk higher up — though exact local El Jem seat inscriptions rarely survive.", "Point"),
                new LineSpec("Hajj Amor Khelifi", "From here, the entire city watched processions, athletic displays, gladiatorial bouts, and wild-beast hunts staged on the sunlit sand below.", "Talk"),
                new LineSpec("Hajj Amor Khelifi", "Pause for a breath... let the sunlit stones carry your imagination back to Thysdrus in 238 AD.", "LookAround", true));

            DialogueData dlgRomCraftsman = UpsertDialogue(
                "Assets/Data/Dialogue/DLG_ROM_CRAFTSMAN_01.asset", "DLG_ROM_CRAFTSMAN_01", HistoricalPeriod.Roman238AD,
                "Today's lion hunt will inspire mosaics across all of Thysdrus!",
                new LineSpec("Marcus Flavius", "Watch closely, friend! I am sketching the arena spectacles for a patron's villa mosaic.", "Talk"));

            DialogueData dlgRomMerchant = UpsertDialogue(
                "Assets/Data/Dialogue/DLG_ROM_MERCHANT_01.asset", "DLG_ROM_MERCHANT_01", HistoricalPeriod.Roman238AD,
                "Fresh figs and Posca wine before the beast hunt begins!",
                new LineSpec("Lucius Sempronius", "Refreshments before you take your tier! The proconsul has brought a fierce Numidian lion to the sand today!", "Point"));

            DialogueData dlgRomGuard = UpsertDialogue(
                "Assets/Data/Dialogue/DLG_ROM_GUARD_01.asset", "DLG_ROM_GUARD_01", HistoricalPeriod.Roman238AD,
                "Raise your shield (RMB/Q) before the lion pounces, and strike with your gladius (LMB/F)!",
                new LineSpec("Centurion Valerius", "Hold fast, gladiator! The crowd is watching. Watch the lion's crouch before it lunges!", "Point"));

            DialogueData dlgRomCitizen = UpsertDialogue(
                "Assets/Data/Dialogue/DLG_ROM_CITIZEN_01.asset", "DLG_ROM_CITIZEN_01", HistoricalPeriod.Roman238AD,
                "May fortune favor the brave on the sand!",
                new LineSpec("Citizen of Thysdrus", "Hear the amphitheatre roar! Every tier from podium to portico is packed for the games.", "Wave"));

            DialogueData dlgRomWorker = UpsertDialogue(
                "Assets/Data/Dialogue/DLG_ROM_WORKER_01.asset", "DLG_ROM_WORKER_01", HistoricalPeriod.Roman238AD,
                "The beast cage has been lifted — stay sharp!",
                new LineSpec("Arena Handler", "We hoisted that desert lion straight from the hypogeum passages. Keep your blade ready!", "Talk"));

            // 3b. Ancient Exploration Mode Dialogues (peaceful 238 AD Thysdrus exploration)
            UpsertDialogue(
                "Assets/Data/Dialogue/DLG_ANC_ARENA_GUIDE.asset", "DLG_ANC_ARENA_GUIDE", HistoricalPeriod.Roman238AD,
                "Walk freely across the arena sand and explore the vaulted galleries above and below.",
                new LineSpec("Sextus Julius (Arena Guide)", "Salve, traveler! You stand upon the timber-and-sand arena floor of Thysdrus, freshly raked between festivals.", "Wave"),
                new LineSpec("Explorer (You)", "How did the builders keep thirty thousand spectators safe from the wild beasts on this floor?", "Talk", false, "MP_ANC_ARENA_Q1", DialogueSpeakerType.MainPlayer),
                new LineSpec("Sextus Julius (Arena Guide)", "Look to the perimeter: a three-and-a-half-metre dressed limestone podium wall shields the front tiers, and bronze-tipped nets could be rigged above it during venationes.", "Point"),
                new LineSpec("Sextus Julius (Arena Guide)", "Today the gates stand quiet. Take your time exploring the cavea seating, the outer arcades, and the subterranean corridors beneath us.", "Talk"));

            UpsertDialogue(
                "Assets/Data/Dialogue/DLG_ANC_CAVEA_USHER.asset", "DLG_ANC_CAVEA_USHER", HistoricalPeriod.Roman238AD,
                "Each staircase — or vomitorium — guides citizens straight to their assigned tier.",
                new LineSpec("Cassius (Cavea Usher)", "Good day! Between spectacles, you can see how cleanly the sloped stone seating rises in three grand rings.", "Wave"),
                new LineSpec("Cassius (Cavea Usher)", "Civic magistrates and wealthy olive-oil patrons sit closest to the podium, while merchants, artisans, and townsfolk climb the radial stairs to the upper porticos.", "Point"),
                new LineSpec("Cassius (Cavea Usher)", "From sixty-four vaulted entrances around the exterior, crowds can fill or empty the entire cavea in minutes without congestion.", "Talk"));

            UpsertDialogue(
                "Assets/Data/Dialogue/DLG_ANC_HYPOGEUM_WORKER.asset", "DLG_ANC_HYPOGEUM_WORKER", HistoricalPeriod.Roman238AD,
                "Mind the timber rigging along the central gallery — the crews are resetting the stage.",
                new LineSpec("Felix (Hypogeum Foreman)", "Careful on the stone steps, friend! Down here, nearly four metres below the sand, is where the real work of the amphitheatre happens.", "Wave"),
                new LineSpec("Explorer (You)", "How did you move scenery and cages from these dark rooms up onto the sunlit arena?", "Talk", false, "MP_ANC_HYPO_Q1", DialogueSpeakerType.MainPlayer),
                new LineSpec("Felix (Hypogeum Foreman)", "Across Roman arenas, teams use wooden capstans, counterweights, and inclined ramps beneath removable deck planks to hoist performers, scenery, and caged animals smoothly into view.", "Point"),
                new LineSpec("Felix (Hypogeum Foreman)", "When the lamps are lit in these vaulted side chambers, the air stays cool even under the Tunisian midday sun.", "Talk"));

            UpsertDialogue(
                "Assets/Data/Dialogue/DLG_ANC_CRAFTSMAN.asset", "DLG_ANC_CRAFTSMAN", HistoricalPeriod.Roman238AD,
                "Salakta limestone carves cleanly when fresh, then hardens under the Mediterranean sun.",
                new LineSpec("Marcus Flavius (Master Mason)", "Notice the tight ashlar courses of these piers. Carts haul warm shell-limestone from coastal quarries near Salakta so masons can dress each block to fit without thick mortar.", "Point"),
                new LineSpec("Marcus Flavius (Master Mason)", "In the workshops outside, mosaicists also sketch the arena's lions and horses into vibrant floor tesserae for Thysdrus townhouses.", "Talk"));

            UpsertDialogue(
                "Assets/Data/Dialogue/DLG_ANC_MERCHANT.asset", "DLG_ANC_MERCHANT", HistoricalPeriod.Roman238AD,
                "Spiced wine, roasted chickpeas, and pressed olive oil from the Sahel groves!",
                new LineSpec("Lucius Sempronius (Gallery Vendor)", "Welcome to the southern arcade! On festival days these shaded vaults buzz with vendors selling figs, flatbread, terracotta lamps, and cool posca.", "Wave"),
                new LineSpec("Lucius Sempronius (Gallery Vendor)", "Thysdrus owes its prosperity to the sea of olive groves stretching around the city—it is that harvest that raised these three tiers of stone.", "Talk"));

            UpsertDialogue(
                "Assets/Data/Dialogue/DLG_ANC_ELDER.asset", "DLG_ANC_ELDER", HistoricalPeriod.Roman238AD,
                "May Thysdrus stand as a witness to our city's craftsmanship for centuries to come.",
                new LineSpec("Quintus Aurelius (Elder Citizen)", "I have walked these annular galleries since the first foundations were laid. Few cities in Africa Proconsularis boast a monument to rival Rome's own.", "Talk"),
                new LineSpec("Quintus Aurelius (Elder Citizen)", "Even when the arena is peaceful, listen to the breeze through the arches—you can feel the civic pride of all Thysdrus.", "LookAround"));

            UpsertDialogue(
                "Assets/Data/Dialogue/DLG_ANC_GATE_GUARD.asset", "DLG_ANC_GATE_GUARD", HistoricalPeriod.Roman238AD,
                "The eastern gate is secured for maintenance today. Walk freely!",
                new LineSpec("Centurion Valerius (Gate Guard)", "At ease, citizen! No beast hunts are scheduled today—the eastern gate is open for inspections and maintenance crews.", "Point"),
                new LineSpec("Centurion Valerius (Gate Guard)", "Walk the galleries, speak with our handlers below, and admire the height of the three-storey facade.", "Talk"));

            // 4. Wire prefabs in Assets/Prefabs/Characters/NPCs and Assets/Resources/ElJemCharacters
            WirePair("Modern", "NPC_Mod_LocalGuide", idGuide, dlgGuide);
            WirePair("Modern", "NPC_Mod_MaleArchaeologist", idArchM, dlgArchM);
            WirePair("Modern", "NPC_Mod_FemaleArchaeologist", idArchF, dlgArchF);
            WirePair("Modern", "NPC_Mod_MuseumResearcher", idResearcher, dlgResearcher);
            WirePair("Modern", "NPC_Mod_Visitor_Female", idVisitorF, dlgVisitorF);
            WirePair("Modern", "NPC_Mod_Visitor_Male", idVisitorM, dlgVisitorM);

            WirePair("Roman", "NPC_Rom_Craftsman", idRomCraftsman, dlgRomCraftsman);
            WirePair("Roman", "NPC_Rom_Merchant", idRomMerchant, dlgRomMerchant);
            WirePair("Roman", "NPC_Rom_ElderCitizen", idRomElder, dlgRomCitizen);
            WirePair("Roman", "NPC_Rom_MaleCitizen", idRomCitizenM, dlgRomCitizen);
            WirePair("Roman", "NPC_Rom_FemaleCitizen_1", idRomCitizenF1, dlgRomCitizen);
            WirePair("Roman", "NPC_Rom_FemaleCitizen_2", idRomCitizenF2, dlgRomCitizen);
            WirePair("Roman", "NPC_Rom_AmphitheatreWorker", idRomWorker, dlgRomWorker);
            WirePair("Roman", "NPC_Rom_PorterWorker", idRomPorter, dlgRomWorker);

            // 5. Create NPC_Mod_CaveaElder.prefab (older male in Cavea) & NPC_Mod_UndergroundGuide.prefab
            string elderPrefab = "Assets/Prefabs/Characters/NPCs/Modern/NPC_Mod_CaveaElder.prefab";
            string elderRes = "Assets/Resources/ElJemCharacters/NPC_Mod_CaveaElder.prefab";
            CopyAndWirePrefab("Assets/Prefabs/Characters/NPCs/Modern/NPC_Mod_MaleArchaeologist.prefab", elderPrefab, idCaveaElder, dlgCaveaElder, tintHairSilver: true);
            CopyAssetOverwrite(elderPrefab, elderRes);

            string ugPrefab = "Assets/Prefabs/Characters/NPCs/Modern/NPC_Mod_UndergroundGuide.prefab";
            string ugRes = "Assets/Resources/ElJemCharacters/NPC_Mod_UndergroundGuide.prefab";
            CopyAndWirePrefab("Assets/Prefabs/Characters/NPCs/Modern/NPC_Mod_LocalGuide.prefab", ugPrefab, idUndergroundGuide, dlgUnderground, tintHairSilver: false);
            CopyAssetOverwrite(ugPrefab, ugRes);

            // 5b. Copy extra Chapter 02 Roman crowd prefabs into Resources/ElJemCharacters so Roman_ElJem has full crowd diversity
            string[] extraCrowdPaths =
            {
                "Assets/Characters/Chapter02/Spectators/CH2_CROWD_05.prefab",
                "Assets/Characters/Chapter02/Spectators/CH2_CROWD_06.prefab",
                "Assets/Characters/Chapter02/Spectators/CH2_CROWD_07.prefab",
                "Assets/Characters/Chapter02/Spectators/CH2_CROWD_08.prefab",
                "Assets/Characters/Chapter02/Spectators/CH2_CROWD_09.prefab",
                "Assets/Characters/Chapter02/Spectators/CH2_CROWD_10.prefab",
                "Assets/Characters/Chapter02/Spectators/CH2_ORDINARY_SPEC.prefab",
                "Assets/Characters/Chapter02/Spectator/CH2_SPECTATOR.prefab",
                "Assets/Characters/Chapter02/ArenaNPCs/CH2_SPEC_ELDER.prefab",
                "Assets/Characters/Chapter02/ArenaNPCs/CH2_SPEC_F1.prefab",
                "Assets/Characters/Chapter02/ArenaNPCs/CH2_SPEC_M2.prefab",
                "Assets/Characters/Chapter02/ArenaStaff/CH2_WATER_CARRIER.prefab"
            };
            foreach (string src in extraCrowdPaths)
            {
                if (File.Exists(src))
                    CopyAssetOverwrite(src, "Assets/Resources/ElJemCharacters/" + Path.GetFileName(src));
            }

            // 6. Create NPC_Rom_Guard.prefab (Roman Guard)
            string guardPrefab = "Assets/Prefabs/Characters/NPCs/Roman/NPC_Rom_Guard.prefab";
            string guardRes = "Assets/Resources/ElJemCharacters/NPC_Rom_Guard.prefab";
            string guardSource = File.Exists("Assets/Characters/Chapter02/Gladiators/CH2_GLAD_MURMILLO.prefab")
                ? "Assets/Characters/Chapter02/Gladiators/CH2_GLAD_MURMILLO.prefab"
                : "Assets/Prefabs/Characters/NPCs/Roman/NPC_Rom_MaleCitizen.prefab";
            CopyAndWirePrefab(guardSource, guardPrefab, idRomGuard, dlgRomGuard, tintHairSilver: false);
            CopyAssetOverwrite(guardPrefab, guardRes);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string summary = ElJemUrpAndSetup.RunAllSetup();
            Debug.Log("[ElJemAssetRepairAndSetup] Completed.\n" + summary);
        }

        private static void WirePair(string sub, string name, CharacterIdentityData id, DialogueData dlg)
        {
            WirePrefab("Assets/Prefabs/Characters/NPCs/" + sub + "/" + name + ".prefab", id, dlg);
            WirePrefab("Assets/Resources/ElJemCharacters/" + name + ".prefab", id, dlg);
        }

        private static void WirePrefab(string path, CharacterIdentityData id, DialogueData dlg)
        {
            if (!File.Exists(path)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) return;
            var beh = root.GetComponent<NPCBehaviorController>();
            var inter = root.GetComponent<NPCInteractable>();
            if (beh != null) beh.Configure(id);
            if (inter != null) inter.Configure(id, dlg);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void CopyAndWirePrefab(string srcPath, string dstPath, CharacterIdentityData id, DialogueData dlg, bool tintHairSilver)
        {
            CopyAssetOverwrite(srcPath, dstPath);
            GameObject root = PrefabUtility.LoadPrefabContents(dstPath);
            if (root == null) return;
            root.name = Path.GetFileNameWithoutExtension(dstPath);
            root.tag = "NPC";

            var beh = root.GetComponent<NPCBehaviorController>() ?? root.AddComponent<NPCBehaviorController>();
            var inter = root.GetComponent<NPCInteractable>() ?? root.AddComponent<NPCInteractable>();
            beh.Configure(id);
            inter.Configure(id, dlg);

            if (tintHairSilver)
            {
                // Slightly silver-grey hair/beard materials on elder instance without touching shared material assets
                foreach (var rend in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (rend.name.ToLowerInvariant().Contains("hair") || rend.name.ToLowerInvariant().Contains("beard"))
                    {
                        var mats = rend.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            if (mats[i] == null) continue;
                            var copy = new Material(mats[i]);
                            if (copy.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", new Color(0.76f, 0.76f, 0.78f, 1f));
                            else if (copy.HasProperty("_Color")) copy.color = new Color(0.76f, 0.76f, 0.78f, 1f);
                            string matPath = "Assets/Data/Characters/" + root.name + "_Hair_" + i + ".mat";
                            AssetDatabase.DeleteAsset(matPath);
                            AssetDatabase.CreateAsset(copy, matPath);
                            mats[i] = copy;
                        }
                        rend.sharedMaterials = mats;
                    }
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, dstPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void CopyAssetOverwrite(string src, string dst)
        {
            if (File.Exists(dst))
                AssetDatabase.DeleteAsset(dst);
            AssetDatabase.CopyAsset(src, dst);
        }

        private static CharacterIdentityData UpsertIdentity(string path, string id, string displayName, string role, HistoricalPeriod period, string bio, NPCIdleBehavior idle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<CharacterIdentityData>(path);
            if (existing == null)
            {
                if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
                existing = ScriptableObject.CreateInstance<CharacterIdentityData>();
                AssetDatabase.CreateAsset(existing, path);
            }
            existing.characterId = id;
            existing.displayName = displayName;
            existing.roleTitle = role;
            existing.historicalPeriod = period;
            existing.historicalContextBio = bio;
            existing.idleBehavior = idle;
            existing.greetingTrigger = "Wave";
            existing.talkingTrigger = "Talk";
            existing.ambientActionTrigger = "LookAround";
            existing.walkSpeed = 1.45f;
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static DialogueData UpsertDialogue(string path, string id, HistoricalPeriod period, string repeatLine, params LineSpec[] specs)
        {
            var existing = AssetDatabase.LoadAssetAtPath<DialogueData>(path);
            if (existing == null)
            {
                if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
                existing = ScriptableObject.CreateInstance<DialogueData>();
                AssetDatabase.CreateAsset(existing, path);
            }
            existing.dialogueId = id;
            existing.period = period;
            existing.repeatGreetingLine = repeatLine;
            existing.lines = new List<DialogueLine>();
            int idx = 1;
            foreach (var s in specs)
            {
                existing.lines.Add(new DialogueLine
                {
                    speakerType = s.SpeakerType,
                    speakerNameOverride = s.Speaker,
                    text = s.Text,
                    npcAnimationTrigger = s.Trigger,
                    voiceClipKey = !string.IsNullOrEmpty(s.VoiceKey) ? s.VoiceKey : $"{id}_{idx:00}",
                    concludesFlashback = s.ConcludesFlashback
                });
                idx++;
            }
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static HistoricalObjectData UpsertArtifact(string path, string id, string title, string dateEst, string desc, string fbTitle, string fbSub, string spawnName, float duration, bool crouch)
        {
            var existing = AssetDatabase.LoadAssetAtPath<HistoricalObjectData>(path);
            if (existing == null)
            {
                if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
                existing = ScriptableObject.CreateInstance<HistoricalObjectData>();
                AssetDatabase.CreateAsset(existing, path);
            }
            existing.objectId = id;
            existing.objectTitle = title;
            existing.dateEstimate = dateEst;
            existing.archaeologicalDescription = desc;
            existing.flashbackTitle = fbTitle;
            existing.flashbackSubtitle = fbSub;
            existing.additiveFlashbackSceneName = "Roman_ElJem";
            existing.flashbackSpawnPointName = spawnName;
            existing.suggestedSceneDuration = duration;
            existing.useCrouchInspect = crouch;
            EditorUtility.SetDirty(existing);
            return existing;
        }
    }
}
