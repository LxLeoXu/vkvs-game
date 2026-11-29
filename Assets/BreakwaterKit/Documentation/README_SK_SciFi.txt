PROJECT BREAKWATER — SCI-FI BOJOVÉ LODE A KRÍŽNIKY

DOPLNOK K PÔVODNÝM UNITY ASSETOM
4 originálne 3D modely (2 bitevné lode + 2 krížniky), low-poly, inšpirované
iba žánrom námornej stratégie. Nie sú prevzaté z Gunship Battle.

MODELY
- BW_Ship_Obsidian_Battleship: veľká futuristická bitevná loď, azúrové svetlá.
- BW_Ship_Aurora_Battleship: experimentálna bitevná loď, fialové reaktory.
- BW_Ship_Neonwake_Cruiser: rýchly sci-fi krížnik so senzormi.
- BW_Ship_Eclipse_Cruiser: obrnený krížnik s oranžovo-zlatými svetlami.

INŠTALÁCIA DOPLNKU (ak máš starý BreakwaterKit)
1. Rozbaľ ZIP súbor.
2. Skopíruj priečinok Assets/BreakwaterKit do priečinka Assets svojho Unity
   projektu. V existujúcom projekte zluč priečinky; súbor BW_Palette.mtl
   môžeš nahradiť novým – všetky staré farby zostávajú zachované.
3. Počkaj, kým Unity naimportuje súbory .obj.
4. Spusti Tools > Breakwater > Sci-Fi > 3. Build Ship Prefabs.
5. Spusti Tools > Breakwater > Sci-Fi > 4. Create Showcase Scene.
6. Otvor Assets/BreakwaterKit/Scenes/Breakwater_SciFi_Fleet_Showcase.unity.
7. V Prefabs nájdeš 4 nové lode. Modely sú v Models/Ships a ikony v Textures/Icons.

PRE ČISTÝ UNITY PROJEKT
Jednoduchšie je stiahnuť KOMPLETNÝ KIT (pôvodných 27 + 4 nové assety),
ktorý už obsahuje všetky súčasti pôvodného balíka.

TECHNICKÉ POZNÁMKY
- Objekty sú vo formáte OBJ + MTL; 1 jednotka = 1 meter; +Z = predok lode.
- Každá loď má približne 9–10 oddelených mesh skupín (podľa materiálov),
  vhodné pre prototyp mobilnej stratégie.
- Emisné (svietiace) materiály pripraví priložený Unity Editor skript.
- Nie sú pripravené animácie, fyzika, kolízie, zbrane, AI ani herné systémy.
- Unity nebolo dostupné na priame otestovanie scény; výsledok môže
  vyžadovať malé úpravy podľa Render Pipeline.
- Sci-fi modely aj ich geometriu môžeš upravovať. Python zdroj je priložený.
- Modely sú originálne vytvorené pre tvoj vlastný single-player projekt.
