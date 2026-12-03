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
const inspect=await p.inspect({select:'$.slides[*]',include:['id','index','elements.id','elements.kind','elements.name','elements.text','elements.position','elements.style']});
await fs.writeFile('.presentation-edit/before.json',JSON.stringify(inspect.records,null,2));
for(let i=0;i<p.slides.items.length;i++){let b=await p.export({slide:p.slides.items[i],format:'png',scale:1});await fs.writeFile(`.presentation-edit/before-${i+1}.png`,new Uint8Array(await b.arrayBuffer()));}
console.log('Imported '+p.slides.items.length+' slides');
