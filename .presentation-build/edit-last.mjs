import fs from 'node:fs/promises';
import path from 'node:path';
import {pathToFileURL} from 'node:url';
const root=process.cwd();
const skill='C:/Users/homol/.codex/plugins/cache/openai-primary-runtime/presentations/26.1130.10127/skills/presentations';
const runtime='C:/Program Files/WindowsApps/OpenAI.CodexPrimaryRuntime.v26-1130-87-0_26.1130.87.0_x64__3k8sg7r9htsxt/dependencies';
process.env.RUNTIME_NODE_MODULES=runtime+'/node/node_modules';
const {importRuntimeModule}=await import(pathToFileURL(skill+'/container_tools/runtime_helpers.mjs'));
const {Presentation,PresentationFile,FileBlob}=await importRuntimeModule('@oai/artifact-tool');
const {resolvePresentationFont,makeSpeakerNotesParagraphs,finalizePresentation}=await import(pathToFileURL(skill+'/container_tools/artifact_tool_utils.mjs'));
const {defineLayoutSlot,fillLayoutSlot,addSlideNumber}=await import(pathToFileURL(skill+'/container_tools/native_layout_slots.mjs'));
const font=resolvePresentationFont();

const p=await PresentationFile.importPptx(await FileBlob.load('C:/Users/homol/Downloads/Breakwater_Skirmish_prezentacia (1).pptx'));
await fs.mkdir('.presentation-edit',{recursive:true});

const changes={
 'sh/n6dcr65o':'Herné systémy a logovanie',
 'sh/cf2tcr61':'Čo hra obsahuje',
 'sh/z2tcnm5s':'Ťažba a správa energie\nVýstavba základne a výroba lodí\nNámorný boj proti AI\nObsadenie letiska a letecké hliadky\nMinimapa a odhaľovanie nepriateľa',
 'sh/yhkbe1o7':'Čo zaznamenáva logging',
 'sh/l4bupwny':'Čas a typ hernej udalosti\nVýstavbu a nákupy jednotiek\nStraty lodí a obsadenie letiska\nTrvanie zápasu a jeho výsledok',
 'sh/oryp8fah':'Vzorové výsledky testovania',
 'sh/zi98nu94':'Výsledky z logov a feedbacku',
 'sh/87ipkzal':'8 z 10 zvládlo ovládanie bez pomoci\n7 z 10 obsadilo letisko\nPriemerný zápas: 8 min 40 s\nPriemerná zábava: 4,2 z 5',
 'sh/ml07i9sv':'Čo zlepšíme v ďalšej verzii',
 'sh/7m98ru9g':'Doplníme krátky návod na ovládanie.\nOveríme, prečo 3 hráči nezískali letisko.\nVyváženie overíme na väčšej vzorke.'
};
for(const [id,text] of Object.entries(changes))p.resolve(id).text=text;
for(const id of ['sh/z2tcnm5s','sh/l4bupwny','sh/87ipkzal','sh/7m98ru9g']){
 const t=p.resolve(id);t.position={...t.position,height:260};t.text.style={fontFamily:'Arial',fontSize:'21pt',color:'#EDF5F4',insets:0};
}
for(const id of ['sh/zi98nu94','sh/ml07i9sv'])p.resolve(id).text.style={fontFamily:'Arial',fontSize:'24pt',bold:true,color:id==='sh/zi98nu94'?'#55D5C2':'#E8BE69',insets:0};
function text(slide,name,value,y,size,color='#A4BCC5'){
 const t=slide.shapes.add({name,geometry:'textbox',position:{left:64,top:y,width:1152,height:55},fill:'none',line:{fill:'none',width:0}});
 t.text=value;t.text.style={fontFamily:'Arial',fontSize:size+'pt',color,insets:0};return t;
}
const five=p.resolve('sl/i107q5of'),six=p.resolve('sl/x8f69ofe');
text(five,'Scenario disclosure','Ukážkový scenár s doplneným herným logovaním',134,18);
text(five,'Logging use','Záznam zápasu umožňuje porovnať stratégiu hráča s výsledkom.',585,20);
text(six,'Sample definition','Modelové údaje: 10 hráčov, každý odohral jeden zápas',134,18);
text(six,'Illustrative data disclosure','Čísla sú vymyslené na ilustráciu vyhodnotenia, nie výsledky reálneho testu.',592,16,'#E8BE69');
five.speakerNotes.text=makeSpeakerNotesParagraphs({cues:['Približne 30 sekúnd.','V tomto ukážkovom scenári už máme herné logovanie. Hra spája ťažbu, správu energie, budovanie základne a námorný boj proti AI. Letisko dopĺňa boj o strategické územie a umožňuje kupovať letecké hliadky. Logy zachytávajú čas udalostí, výrobu a straty jednotiek, obsadenie letiska aj výsledok zápasu. Vďaka nim môžeme porovnať postup hráča s jeho spätnou väzbou.'],sources:['Herné mechaniky vychádzajú zo zdrojového kódu Breakwater Skirmish.','Kompletné herné logovanie je predpoklad tohto ukážkového scenára. Jeho implementácia sa touto úpravou prezentácie nepotvrdzuje.']});
six.speakerNotes.text=makeSpeakerNotesParagraphs({cues:['Približne 30 sekúnd.','Na ilustráciu sme pripravili modelové vyhodnotenie desiatich hráčov, každý s jedným zápasom. Osem zvládlo ovládanie bez pomoci a sedem obsadilo letisko. Priemerný zápas trval osem minút a štyridsať sekúnd. Zábavu hodnotili v priemere na 4,2 z piatich. Z takéhoto výsledku by vyplynulo doplnenie krátkeho návodu a overenie, prečo niektorí hráči letisko nezískali. Čísla sú vymyslené a slúžia len na ukážku postupu.'],sources:['Modelové údaje vytvorené na žiadosť používateľa. Nejde o merania ani o skutočné odpovede účastníkov.','Vzorka: 10 modelových hráčov, po jednom zápase. Ovládanie 8/10, obsadenie letiska 7/10. Priemerné trvanie 520 sekúnd. Zábava na stupnici 1 až 5, kde 5 je najvyššie hodnotenie.']});
for(let i=0;i<p.slides.items.length;i++){let b=await p.export({slide:p.slides.items[i],format:'png',scale:1});await fs.writeFile(`.presentation-edit/after-${i+1}.png`,new Uint8Array(await b.arrayBuffer()));}
await(await PresentationFile.exportPptx(p)).save('.presentation-edit/edited-draft.pptx');
console.log('Edited slides 5 and 6');
