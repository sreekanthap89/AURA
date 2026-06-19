import * as THREE from 'three';

export function generateSpearFormation(particleCount) {
    const positions = new Float32Array(particleCount * 3);
    const spearHeight = 4.0;
    const maxRadius = 0.8;

    for (let i = 0; i < particleCount; i++) {
        const t = (i / particleCount) * 2 - 1;  // -1 to 1 (bottom to top)
        const radius = (1 - Math.abs(t)) * maxRadius; // tapers at tips
        const angle = Math.random() * Math.PI * 2;
        
        positions[i * 3] = Math.cos(angle) * radius * (0.5 + Math.random() * 0.5);
        positions[i * 3 + 1] = t * spearHeight;
        positions[i * 3 + 2] = Math.sin(angle) * radius * (0.5 + Math.random() * 0.5);
    }
    return positions;
}
