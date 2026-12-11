using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElJem.Discovery
{
    public enum DiscoveryCategory
    {
        MainLandmark,
        Architecture,
        Engineering,
        CultureAndSpectacles,
        Archaeology
    }

    [Serializable]
    public sealed class DiscoveryEntrySpec
    {
        public string id;
        public string title;
        public string subtitle;
        public string guideName;
        public string guideRole;
        public DiscoveryCategory category;
        public bool isMainStoryStep;
        public Vector3 worldPosition;
        public string narratorVoiceKey;
        [TextArea(2, 4)] public string narratorSubtitle;
        [TextArea(3, 6)] public string journalText;
        [TextArea(2, 4)] public string historicalAccuracyNote;
    }

    /// <summary>
    /// Authoritative catalog of El Jem's historical storytelling locations & educational notes.
    /// Keeps verified archaeology distinct from general Roman amphitheatre context and reconstructions.
    /// </summary>
    public static class HistoricalDiscoveryCatalog
    {
        public static List<DiscoveryEntrySpec> BuildPresentDayLocations()
        {
            return new List<DiscoveryEntrySpec>
            {
                new DiscoveryEntrySpec
                {
                    id = "LOC_ENTRANCE",
                    title = "Monumental Entrance & Thysdrus",
                    subtitle = "West Arrival Approach",
                    guideName = "Hassan Bouazizi",
                    guideRole = "Heritage Site Guide",
                    category = DiscoveryCategory.MainLandmark,
                    isMainStoryStep = true,
                    worldPosition = new Vector3(-36.5f, 0.05f, -5.8f),
                    narratorVoiceKey = "NAR_LOC_ENTRANCE",
                    narratorSubtitle = "Rising above the olive plains of central Tunisia, the amphitheatre of El Jem marks the prosperity of ancient Thysdrus in the third century AD.",
                    journalText = "El Jem stands on the site of ancient Thysdrus, a wealthy agricultural city of Roman Africa Proconsularis nourished by olive-oil commerce. Constructed in the first half of the 3rd century AD (traditionally associated with c. 238 AD), the elliptical monument measures roughly 148 by 122 metres and rose about 36 metres high, accommodating an estimated 30,000 to 35,000 spectators.",
                    historicalAccuracyNote = "Verified site fact: Monument scale, date range (3rd century AD), and Thysdrus olive-oil economy are well documented archaeologically."
                },
                new DiscoveryEntrySpec
                {
                    id = "LOC_STONEWORK",
                    title = "Limestone Masonry & Conservation",
                    subtitle = "Western Eroded Piers",
                    guideName = "Dr. Karim Mansour",
                    guideRole = "Field Archaeologist",
                    category = DiscoveryCategory.Archaeology,
                    isMainStoryStep = false,
                    worldPosition = new Vector3(-22.5f, 0.05f, -7.2f),
                    narratorVoiceKey = "NAR_LOC_STONEWORK",
                    narratorSubtitle = "Every block here tells a story of local geology: soft golden-beige limestone quarried along the Tunisian coast, shaped without mortar in its monumental piers.",
                    journalText = "Unlike Rome's travertine and brick-faced concrete, El Jem was built predominantly of dressed blocks of local calcareous sandstone (lumachellic limestone) brought from coastal quarries such as Salakta. While easy to carve, the stone erodes in wind and rain; centuries of stone reuse and breaches in the 17th century removed much of the western side before modern UNESCO conservation stabilized the surviving fabric.",
                    historicalAccuracyNote = "Verified site fact: Use of local shell-limestone and historical breaches in the western elevation are established by conservation surveys."
                },
                new DiscoveryEntrySpec
                {
                    id = "LOC_ARCHES",
                    title = "Three-Tiered Arcade & Circulation",
                    subtitle = "Southern Ambulatory Galleries",
                    guideName = "Prof. Salma Gharbi",
                    guideRole = "Architectural Historian",
                    category = DiscoveryCategory.Architecture,
                    isMainStoryStep = false,
                    worldPosition = new Vector3(-15.5f, 0.05f, -27.5f),
                    narratorVoiceKey = "NAR_LOC_ARCHES",
                    narratorSubtitle = "Sixty-four radial bays and three superimposed tiers of arches once encircled the monument, guiding tens of thousands of visitors smoothly from street to seat.",
                    journalText = "El Jem's exterior facade rises in three superimposed arcaded storeys framed by engaged Corinthian and Composite half-columns. Behind the outer wall, vaulted annular galleries and radial stairways (vomitoria) separated visitor traffic efficiently—allowing spectators to reach their assigned seating tiers without crossing the service routes of arena attendants.",
                    historicalAccuracyNote = "Verified site fact: Three surviving storeys with 64-bay rhythmic arcading and vaulted radial/annular galleries."
                },
                new DiscoveryEntrySpec
                {
                    id = "LOC_SOUTH_FACADE",
                    title = "The 36-Metre Surviving Elevation",
                    subtitle = "Southeast Inner Arcade",
                    guideName = "Karim Ben Salah",
                    guideRole = "Architectural Photographer",
                    category = DiscoveryCategory.Architecture,
                    isMainStoryStep = false,
                    worldPosition = new Vector3(14.5f, 0.05f, -14.5f),
                    narratorVoiceKey = "NAR_LOC_SOUTH_FACADE",
                    narratorSubtitle = "Here on the southern arc, the full height of the Roman facade endures against the Mediterranean sky—a rare survival among North African monuments.",
                    journalText = "While the western half of the amphitheatre survives mostly as monumental foundation piers, the southeastern arc retains all three arcaded levels up to the upper entablature. Designated a UNESCO World Heritage Site in 1979, El Jem remains the largest Roman amphitheatre standing in North Africa.",
                    historicalAccuracyNote = "Verified site fact: UNESCO inscription in 1979 and asymmetric preservation between southern facade and western piers."
                },
                new DiscoveryEntrySpec
                {
                    id = "LOC_CAVEA",
                    title = "The Cavea & Spectator Tiers",
                    subtitle = "Northern Rebuilt Seating",
                    guideName = "Hajj Amor Khelifi",
                    guideRole = "Elder Custodian & Storyteller",
                    category = DiscoveryCategory.CultureAndSpectacles,
                    isMainStoryStep = true,
                    worldPosition = new Vector3(0f, 5.1f, 24.6f),
                    narratorVoiceKey = "NAR_LOC_CAVEA",
                    narratorSubtitle = "From the sloped stone tiers of the cavea, thirty thousand voices once looked down toward the sunlit arena floor.",
                    journalText = "The seating bowl—the cavea—rose in stepped concentric tiers above a protective podium wall. In Roman amphitheatres generally, seating reflected social status: civic magistrates and prominent elites sat closest to the arena podium, while ordinary citizens and lower ranks occupied higher tiers. While exact local seat-assignment inscriptions at El Jem are largely unpreserved, the rebuilt northern tiers clearly demonstrate the monument's sightlines and scale.",
                    historicalAccuracyNote = "Historical distinction: General Roman cavea hierarchy is well attested across the Empire; exact local El Jem tier inscriptions are mostly lost."
                },
                new DiscoveryEntrySpec
                {
                    id = "LOC_ARENA",
                    title = "The Central Arena & Spectacles",
                    subtitle = "Arena Floor & Viewing Deck",
                    guideName = "Dr. Nadia Ben Ali",
                    guideRole = "Arena Archaeologist",
                    category = DiscoveryCategory.CultureAndSpectacles,
                    isMainStoryStep = true,
                    worldPosition = new Vector3(-7.5f, 0.05f, 5.0f),
                    narratorVoiceKey = "NAR_LOC_ARENA",
                    narratorSubtitle = "At the heart of the ellipse lies the 65-metre sand arena—called 'harena' in Latin—where Roman games and beast hunts once unfolded.",
                    journalText = "Measuring roughly 65 by 39 metres, the central arena was originally covered with timber planking and sand over the subterranean galleries, enclosed by a steep podium wall roughly 3.5 metres high to shield spectators. In the playable mission ahead, you experience a representative educational reconstruction of a gladiator-versus-Numidian-lion venatio inspired by Roman African spectacles, rather than a documented historical duel at El Jem.",
                    historicalAccuracyNote = "Educational reconstruction notice: The gladiator-versus-lion duel represents general Roman venationes practices, not a specific recorded match at El Jem."
                },
                new DiscoveryEntrySpec
                {
                    id = "LOC_UNDERGROUND",
                    title = "The Subterranean Hypogeum",
                    subtitle = "Underground Service Galleries",
                    guideName = "Dr. Tarek Jaziri",
                    guideRole = "Subterranean Excavations Lead",
                    category = DiscoveryCategory.Engineering,
                    isMainStoryStep = false,
                    worldPosition = new Vector3(2.2f, -4.0f, 0.2f),
                    narratorVoiceKey = "NAR_LOC_UNDERGROUND",
                    narratorSubtitle = "Nearly four metres beneath the arena sand ran the hypogeum—a hidden network of vaulted galleries and side chambers.",
                    journalText = "Two intersecting subterranean galleries cut beneath El Jem's arena floor at a depth of nearly 3.9 metres, flanked by vaulted rooms on either side. Across Roman amphitheatres, underground corridors housed stage machinery, scenery, props, performers, and caged animals, with wooden ramps or rope-driven lifts raising elements up through trapdoors in the arena deck.",
                    historicalAccuracyNote = "Historical distinction: El Jem's cross-shaped gallery layout and vaulted rooms are preserved; timber lift reconstructions are inferred from comparative Roman archaeology."
                },
                new DiscoveryEntrySpec
                {
                    id = "LOC_MOSAIC_LEGACY",
                    title = "Mosaics & Cultural Heritage",
                    subtitle = "Northeast Arena Perimeter",
                    guideName = "Amira Trabelsi",
                    guideRole = "Museum Docent",
                    category = DiscoveryCategory.Archaeology,
                    isMainStoryStep = false,
                    worldPosition = new Vector3(11.8f, 0.05f, 7.6f),
                    narratorVoiceKey = "NAR_LOC_MOSAIC_LEGACY",
                    narratorSubtitle = "Though stone walls endured above ground, Thysdrus's vibrant Roman life also survives in intricate polychrome mosaics discovered in surrounding houses.",
                    journalText = "Wealthy patrons in Roman Thysdrus decorated townhouse reception rooms with elaborate floor mosaics depicting amphitheatre beast hunts, gladiatorial contests, and rural abundance—many now housed at the nearby El Jem Archaeological Museum. These artworks illuminate how spectators remembered and celebrated the spectacles.",
                    historicalAccuracyNote = "Verified site fact: Thysdrus villas yielded world-renowned Roman mosaics featuring amphitheatre scenes, preserved in the El Jem Museum."
                }
            };
        }
    }
}
