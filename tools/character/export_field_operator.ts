import { mkdirSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { buildHuman } from '../../vendor/ara3dgen/src/core/human';
import { triangleCount } from '../../vendor/ara3dgen/src/core/mesh';
import { DEFAULT_PARAMS, PRESETS, type HumanParams } from '../../vendor/ara3dgen/src/core/params';
import { nodeLibrary } from '../../vendor/ara3dgen/scripts/node-assets';
import { planExport, runExport } from '../../vendor/ara3dgen/src/export';

async function main() {
  const output = join(process.cwd(), 'artifacts');
  mkdirSync(output, { recursive: true });
  
  const lib = await nodeLibrary(join(process.cwd(), 'vendor/ara3dgen/public/assets'));
  const params: HumanParams = {
    ...DEFAULT_PARAMS,
    ...PRESETS['The Soldier'],
    name: 'Field Operator',
    detail: 'medium',
    animations: true,
    rig: 'game',
    faceBones: false,
    restPose: 'T',
    weapon: 'none',
  };
  
  const character = await buildHuman(lib, params);
  const settings = {
    mode: 'animated' as const,
    format: 'glb' as const,
    clips: ['idle', 'walk', 'run', 'walk_back', 'strafe_left', 'strafe_right', 'crouch'],
    packaging: 'embedded' as const,
    clipMesh: false,
    rootMotion: false,
    loopSuffix: false,
    weaponFile: 'held' as const,
  };
  const plan = planExport(character, settings);
  const file = await runExport(lib, character, plan);
  const destination = join(output, 'FieldOperator.glb');
  writeFileSync(destination, file.data);
  
  const triangles = triangleCount(character.mesh);
  const report = [
    'SOURCE=3d-gen-TU (MIT code) + MakeHuman CC0 1.0 character data',
    'PRESET=The Soldier',
    'CHARACTER=Field Operator',
    'DETAIL=medium',
    'RIG=65-bone game rig',
    'CLIPS=idle,walk,run,walk_back,strafe_left,strafe_right,crouch',
    'COMBAT_CLIPS=excluded',
    'TRIANGLES=' + triangles,
    'HEIGHT_METRES=' + character.height.toFixed(3),
    'GLB_BYTES=' + file.data.length,
  ].join('\n') + '\n';
  writeFileSync(join(output, 'FieldOperator-report.txt'), report);
  console.log(report);
  console.log('SHOUTER_FIELD_OPERATOR_EXPORTED=' + destination);
  
}

main().catch((error) => {
  console.error(error);
  process.exitCode = 1;
});
