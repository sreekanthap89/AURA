import * as THREE from 'three';

export function createAmbientDust(count, colorHex) {
    const geometry = new THREE.BufferGeometry();
    const positions = new Float32Array(count * 3);
    for(let i=0; i<count * 3; i++) {
        positions[i] = (Math.random() - 0.5) * 10;
    }
    geometry.setAttribute('position', new THREE.BufferAttribute(positions, 3));
    
    const material = new THREE.PointsMaterial({
        color: new THREE.Color(colorHex),
        size: 0.05,
        transparent: true,
        opacity: 0.3,
        blending: THREE.AdditiveBlending
    });
    
    const points = new THREE.Points(geometry, material);
    return points;
}
