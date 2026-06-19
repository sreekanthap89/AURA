import * as THREE from 'three';

export function generateWaveFormation(particleCount, audioLevel = []) {
    const positions = new Float32Array(particleCount * 3);
    const BANDS = 32;
    const totalWidth = 6.0;
    const barWidth = totalWidth / BANDS;
    const maxBarHeight = 3.0;

    for (let i = 0; i < particleCount; i++) {
        const band = Math.floor((i / particleCount) * BANDS);
        const barHeight = audioLevel[band] !== undefined ? audioLevel[band] : Math.random(); // reactive
        
        positions[i * 3] = (band - BANDS/2) * barWidth + (Math.random() - 0.5) * barWidth * 0.8;
        positions[i * 3 + 1] = (Math.random() - 0.5) * barHeight * maxBarHeight;
        positions[i * 3 + 2] = (Math.random() - 0.5) * 0.3;
    }
    return positions;
}
