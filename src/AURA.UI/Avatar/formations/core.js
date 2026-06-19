import * as THREE from 'three';

export function generateCoreFormation(particleCount) {
    const positions = new Float32Array(particleCount * 3);
    const sphereRadius = 1.2;
    const goldenAngle = Math.PI * (3 - Math.sqrt(5));
    
    for (let i = 0; i < particleCount; i++) {
        const y = 1 - (i / (particleCount - 1)) * 2;
        const radiusAtY = Math.sqrt(1 - y * y);
        const theta = goldenAngle * i;
        
        positions[i * 3] = Math.cos(theta) * radiusAtY * sphereRadius;
        positions[i * 3 + 1] = y * sphereRadius;
        positions[i * 3 + 2] = Math.sin(theta) * radiusAtY * sphereRadius;
    }
    return positions;
}
