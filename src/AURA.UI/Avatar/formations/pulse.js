import { generateSpearFormation } from './spear.js';

export function generatePulseFormation(particleCount) {
    // Pulse formation is the same as spear for the base particles
    return generateSpearFormation(particleCount);
}
