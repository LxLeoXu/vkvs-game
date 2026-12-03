import fs from 'node:fs/promises';
import path from 'node:path';
import {pathToFileURL} from 'node:url';
const root=process.cwd();
const skill='C:/Users/homol/.codex/plugins/cache/openai-primary-runtime/presentations/26.1130.10127/skills/presentations';
const runtime='C:/Program Files/WindowsApps/OpenAI.CodexPrimaryRuntime.v26-1130-87-0_26.1130.87.0_x64__3k8sg7r9htsxt/dependencies';
process.env.RUNTIME_NODE_MODULES=runtime+'/node/node_modules';
const {importRuntimeModule}=await import(pathToFileURL(skill+'/container_tools/runtime_helpers.mjs'));
const {Presentation,PresentationFile}=await importRuntimeModule('@oai/artifact-tool');
const {resolvePresentationFont,makeSpeakerNotesParagraphs,finalizePresentation}=await import(pathToFileURL(skill+'/container_tools/artifact_tool_utils.mjs'));
const {defineLayoutSlot,fillLayoutSlot,addSlideNumber}=await import(pathToFileURL(skill+'/container_tools/native_layout_slots.mjs'));
const font=resolvePresentationFont();
const p=Presentation.create({slideSize:{width:1280,height:720}});
const c={bg:'#081E29',fg:'#EDF5F4',muted:'#A4BCC5',a:'#55D5C2',red:'#EA8978',gold:'#E8BE69',sea:'#103744'};
function shape(s,name,x,y,w,h,fill,geometry='rect',stroke='none',sw=0){return s.shapes.add({name,geometry,position:{left:x,top:y,width:w,height:h},fill,line:{fill:stroke,width:sw,style:'solid'}});}
function txt(s,name,text,x,y,w,h,size=22,color=c.fg,bold=false){let t=shape(s,name,x,y,w,h,'none','textbox');t.text=text;t.text.style={fontFamily:font,fontSize:size+'pt',color,bold,verticalAlignment:'top',insets:0};return t;}
const master=p.masters.add('Breakwater body');
addSlideNumber(master,{position:{left:1170,top:666,width:40,height:23},style:{fontFamily:font,fontSize:'11pt',color:c.muted}});
txt(master,'Deck footer','BREAKWATER SKIRMISH',64,665,400,24,11,c.muted);
const layout=p.layouts.add('Body');layout.setParentLayoutId(master.id);
const title=defineLayoutSlot(layout,{name:'Title',type:'title',index:0,position:{left:64,top:55,width:1152,height:64},style:{fontFamily:font,fontSize:'32pt',bold:true,color:c.fg,insets:0}});
const sub=defineLayoutSlot(layout,{name:'Subtitle',type:'subtitle',index:1,position:{left:64,top:128,width:1152,height:50},style:{fontFamily:font,fontSize:'18pt',color:c.muted,insets:0}});
function page(t,st){const s=p.slides.add({layoutId:layout.id});s.background.fill=c.bg;fillLayoutSlot(s,title,t);fillLayoutSlot(s,sub,st);return s;}
function notes(s,time,speech,sources=[]){s.speakerNotes.text=makeSpeakerNotesParagraphs({cues:[time,speech],sources});}
const src=(f)=>'Zdrojový kód projektu: Assets/Breakwater/Skirmish/'+f;

let s=p.slides.add();s.background.fill=c.bg;
const cover=await fs.readFile(path.join(root,'Screenshots/Breakwater.png'));
s.images.add({blob:cover.buffer.slice(cover.byteOffset,cover.byteOffset+cover.byteLength),contentType:'image/png',alt:'Vizuál námornej základne z projektu Breakwater',fit:'cover',crop:{left:.23,top:0,right:.3952183942,bottom:.08},position:{left:640,top:0,width:640,height:720}});
txt(s,'Title','BREAKWATER\nSKIRMISH',64,177,555,180,44,c.fg,true);
txt(s,'Subtitle','Námorná stratégia proti AI',64,390,525,80,25,c.a);
txt(s,'Session','3 minúty predstavenia\nPotom voľné hranie a feedback',64,538,510,80,18,c.muted);
notes(s,'0:00–0:10 (10 s)','Predstavím Breakwater Skirmish, námornú stratégiu proti umelej inteligencii. Ukážem jej cieľ, motiváciu hráča a spôsob, ako chceme vyhodnotiť hranie.',[src('NavalRTS.cs'),'Titulný vizuál: Screenshots/Breakwater.png, záber režimu základne z rovnakého projektu. Nie je to snímka aktuálneho režimu Skirmish.']);

s=page('Cieľ: vybudovať flotilu a poraziť AI','Hráč vyvažuje ekonomiku, obranu základne a útok');
for(const [i,h,b] of [[0,'Získať zdroje','Ťažiť suroviny a doručiť ich\ndo rafinérie.'],[1,'Rozvíjať základňu','Udržať energiu a postaviť\nlodenicu.'],[2,'Rozhodnúť o útoku','Vyrábať lode a obsadiť\nstrategické letisko.']]){let x=64+i*395;txt(s,'Step '+i,'0'+(i+1),x,222,100,70,38,c.a,true);txt(s,'Panel heading',h,x,320,365,45,24,c.fg,true);txt(s,'Explanation',b,x,382,365,100,20,c.muted);}
txt(s,'Victory rule','Výhra: zničiť nepriateľské veliteľstvo a všetky jeho lodenice',64,555,1152,70,24,c.fg,true);
notes(s,'0:10–0:40 (30 s)','Hráč začína so základňou a malou flotilou. Najprv potrebuje príjem zo surovín, dostatok energie a lodenicu na výrobu lodí. Potom sa rozhoduje, koľko investuje do obrany a kedy zaútočí. Zápas vyhrá, keď protivník príde o veliteľstvo aj všetky lodenice. Letisko je vedľajší strategický cieľ: po obsadení umožňuje kupovať lietadlá, ktoré automaticky strážia jeho okolie.',[src('NavalRTS.cs'),src('RTSWorld.cs'),src('RTSAirfield.cs')]);

s=page('SDT: čo môže hráča motivovať','Teória sebaurčenia: autonómia, kompetentnosť a vzťahovosť');
const rows=[['Autonómia','Vyberám si vlastnú stratégiu','Poradie výstavby, zloženie flotily a načasovanie útoku.'],['Kompetentnosť','Vidím dôsledky rozhodnutí','Zdroje, energia, stav jednotiek a výsledok stretu.'],['Vzťahovosť','Zdieľam skúsenosť s ostatnými','Pri spoločnom testovaní a diskusii po hre.']];
rows.forEach((r,i)=>{let y=223+i*123;txt(s,'Panel heading',r[0],64,y,290,45,25,c.a,true);txt(s,'Need',r[1],390,y,820,45,24,c.fg,true);txt(s,'Game example',r[2],390,y+49,820,53,19,c.muted);});
txt(s,'Qualification','Skirmish je hra proti AI. Sociálnu časť dopĺňa spoločné hranie a feedback.',64,610,1152,29,15,c.gold);
notes(s,'0:40–1:15 (35 s)','SDT tu používam ako teóriu sebaurčenia. Autonómia znamená, že hráč môže zvoliť vlastný postup, napríklad rýchly útok alebo pomalšie budovanie ekonomiky. Kompetentnosť podporuje zrozumiteľná spätná väzba: hráč vidí, či mu investícia pomohla a prečo stratil jednotku. Vzťahovosť má tento režim slabšiu, pretože súperom je AI. Pri testovaní ju môžeme podporiť spoločnou diskusiou a porovnaním stratégií. Ide o návrhové predpoklady, ktoré overíme feedbackom.', ['Center for Self-Determination Theory: The Theory, https://selfdeterminationtheory.org/the-theory/',src('RTSInterface.cs'),src('RTSCommander.cs')]);

s=page('Vizualizácia: rýchlo pochopiť bojisko','Mapa, farby tímov, minimapa a kruhy dosahu vysvetľujú herný stav');
shape(s,'Schematic map',110,190,440,440,c.sea);
const mx=x=>330+x*440/1800,mz=z=>410-z*440/1800;
for(const [x,z,r] of [[-800,-580,65],[800,580,65],[0,-550,65],[-370,480,65],[370,-480,65]])shape(s,'Island',mx(x)-r*440/1800,mz(z)-r*440/1800,r*880/1800,r*880/1800,'#52706B','ellipse');
shape(s,'Patrol range',mx(0)-240*440/1800,mz(180)-240*440/1800,480*440/1800,480*440/1800,'none','ellipse',c.gold,2);
shape(s,'Airfield island',mx(0)-20,mz(180)-20,40,40,'#82927A','ellipse');
shape(s,'Runway',mx(0)-4,mz(180)-15,8,30,c.fg);
shape(s,'Player base',mx(-580)-9,mz(-230)-9,18,18,c.a);
shape(s,'AI base',mx(580)-9,mz(230)-9,18,18,c.red);
txt(s,'Player label','Hráč',mx(-580)-30,mz(-230)+22,100,36,17,c.a,true);
txt(s,'AI label','AI',mx(580)-10,mz(230)-44,70,36,17,c.red,true);
txt(s,'Map caption','Schéma podľa polôh v hre',125,598,415,26,12,c.muted);
txt(s,'Panel heading','Letisko ako bod záujmu',650,218,560,50,26,c.fg,true);
txt(s,'Airfield detail','Obsadenie trvá 20 sekúnd\nbez prítomnosti súpera.',650,288,550,90,22,c.muted);
txt(s,'Range highlight','240',650,399,210,82,48,c.gold,true);
txt(s,'Range label','jednotiek dosahu hliadky',850,421,350,55,20,c.fg);
txt(s,'Visual feedback','Farba označuje vlastníka.\nHliadku tvoria kúpené lietadlá.',650,526,560,85,21,c.muted);
notes(s,'1:15–1:50 (35 s)','Na schéme vidno hráča, AI a letisko medzi nimi. Farby rozlišujú vlastníctvo, minimapa pomáha s orientáciou a kruhy ukazujú dosah. Letisko má po úprave polovičnú veľkosť a dosah hliadky 240 jednotiek. Obsadenie trvá dvadsať sekúnd bez prítomnosti súpera. Jeho vlastník môže kúpiť najviac šesť lietadiel, každé za 250 kreditov. Počas hrania chceme zistiť, či hráč tieto pravidlá pochopí bez vysvetľovania.',[src('RTSAirfield.cs'),src('RTSWorld.cs'),src('RTSInterface.cs')]);

s=page('Logovanie: zachytiť priebeh rozhodovania','Dnes máme diagnostiku testov. Herné udalosti sú návrhom ďalšieho kroku');
txt(s,'Panel heading','Čo existuje',64,225,475,48,26,c.a,true);
txt(s,'Current logs','Záznamy validačných kontrol\na chýb v Unity.\n\nPomáhajú overiť pravidlá hry.',64,300,480,220,23,c.fg);
txt(s,'Panel heading','Čo chceme zaznamenávať',650,225,570,48,26,c.gold,true);
txt(s,'Planned events','Čas a typ hernej udalosti\nVýstavbu a nákup jednotiek\nObsadenie letiska\nKoniec zápasu a výsledok',650,300,565,230,23,c.fg);
txt(s,'Interim method','Pri tomto hraní: pozorovateľ si zapisuje momenty neistoty a chyby',64,567,1150,60,21,c.muted);
notes(s,'1:50–2:20 (30 s)','Pri logovaní rozlišujem súčasný stav a plán. V kóde sú diagnostické záznamy validačných testov, ale nemáme hotový záznam celého zápasu. Navrhujem zachytávať čas výstavby, nákup jednotiek, zmenu vlastníka letiska a výsledok hry. Vďaka tomu vieme porovnať rozhodnutia hráča s jeho spätnou väzbou. Zatiaľ si pozorovateľ pri testovaní zapíše chvíle, keď hráč zaváha, nerozumie rozhraniu alebo narazí na chybu.',[src('RTSValidation.cs'),'Návrh testovacieho postupu, nie implementovaná herná telemetria.']);

s=page('Hodnotenie procesu: úprava, test, ďalšia iterácia','Sledujeme zrozumiteľnosť rozhodnutí aj technické fungovanie');
txt(s,'Panel heading','Doterajšia iterácia',64,225,500,50,26,c.a,true);
txt(s,'Iteration','Pôvodné rozmery mapy\nMenšie letisko a kratší dosah\nKupované hliadkové lietadlá',64,300,500,175,23,c.fg);
txt(s,'Validation state','Kompilácia prešla.\nHerné overenie hliadok ešte čaká.',64,514,505,90,19,c.muted);
txt(s,'Panel heading','Čo vyhodnotíme hraním',650,225,565,50,26,c.gold,true);
txt(s,'Evaluation','Rozumie hráč cieľu a ovládaniu?\nMá viac použiteľných stratégií?\nJe letisko primerane výhodné?\nChce si zahrať ďalší zápas?',650,300,565,230,22,c.fg);
notes(s,'2:20–2:50 (30 s)','Proces hodnotím cez konkrétne zmeny a ich overenie. Vrátili sme pôvodné rozmery mapy, zmenšili letisko a zaviedli platené hliadky. Kompilácia prešla, no to ešte nepotvrdzuje dobrý zážitok z hrania. Teraz chceme overiť ovládanie, zrozumiteľnosť cieľa a výhodnosť letiska. Po teste vyberieme jednu najväčšiu prekážku, upravíme ju a rovnakú situáciu otestujeme znova. Tak oddelíme technickú funkčnosť od toho, či hra hráča baví.',[src('RTSValidation.cs'),'História úprav v tomto chate: mapa, letisko, patrol aircraft. Kompilácia prešla, samostatný Unity gameplay test sa nespustil.']);

s=page('Teraz voľné hranie a feedback','Navrhovaný priebeh: 5–8 minút hrania, potom 2 minúty diskusie');
txt(s,'Panel heading','Vyskúšajte vlastný postup',64,225,535,50,26,c.a,true);
txt(s,'Play prompt','Rozviňte základňu a flotilu.\nAk chcete, skúste získať letisko\na kúpiť hliadkové lietadlo.',64,300,535,160,23,c.fg);
txt(s,'Controls','Ľavé tlačidlo: výber\nPravé tlačidlo: pohyb alebo útok\nKoliesko: priblíženie',64,507,535,110,18,c.muted);
txt(s,'Panel heading','Po hraní povedzte',670,225,540,50,26,c.gold,true);
txt(s,'Feedback questions','Čo vás bavilo najviac?\nKde ste nevedeli, čo robiť?\nČo by ste zmenili ako prvé?',670,300,540,180,23,c.fg);
txt(s,'Rating','Zrozumiteľnosť a zábava: 1–5\n1 = nízka, 5 = vysoká',670,525,540,90,20,c.muted);
notes(s,'2:50–3:00 (10 s)','Teraz si hru vyskúšajte vlastným spôsobom. Potom mi povedzte, čo vás bavilo, kde ste sa stratili a čo by ste zmenili ako prvé.',[src('RTSCommander.cs'),'Časy hrania a otázky sú navrhnutým scenárom testovania. Po troch minútach výkladu ponechať slide otvorený.']);

await fs.mkdir(path.join(root,'.presentation-build'),{recursive:true});
for(let i=0;i<p.slides.items.length;i++){
 const blob=await p.export({slide:p.slides.items[i],format:'png',scale:1});
 await fs.writeFile(path.join(root,'.presentation-build',`slide-${i+1}.png`),new Uint8Array(await blob.arrayBuffer()));
}
const candidate=path.join(root,'.presentation-build/draft.pptx');
await(await PresentationFile.exportPptx(p)).save(candidate);
const result=await finalizePresentation({workspaceDir:root,candidatePath:candidate,finalPath:path.join(root,'output/Breakwater_Skirmish_prezentacia.pptx'),pythonExecutable:runtime+'/python/python.exe',integrityValidatorPath:skill+'/container_tools/inspect_presentation_package_integrity.py',layoutValidatorPath:skill+'/container_tools/inspect_presentation_layout_geometry.py',layoutArgs:['--expected-slide-size-emu','12192000,6858000','--validate-bullet-geometry'],fontPolicy:{basis:'design',families:[font]},verifyArtifactToolImport:true,receiptPath:path.join(root,'.presentation-build/validation-final.json')});
console.log(JSON.stringify(result));
