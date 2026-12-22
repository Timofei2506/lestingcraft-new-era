// Canonical terrain block sampler shared by the living-world server and its tests.
// Extracted from the former wildlife module when the fauna simulation was removed;
// the sampler itself is pure terrain and stays the single source of block lookups.
import {sampleBiomes} from './terrain-biomes.js';
export {f, hash, height} from './terrain-legacy.js';

export function sample(x, y, z, seed, edits) {
    const edit = edits.get(`${x},${y},${z}`);
    if (edit) return edit.block;
    return sampleBiomes(x, y, z, seed, 8);
}
