import * as THREE from 'three';

export class PulseRing {
    constructor(y, speed, intensity, colorHex) {
        this.geometry = new THREE.RingGeometry(0.3, 0.35, 64);
        this.material = new THREE.MeshBasicMaterial({
            color: new THREE.Color(colorHex), 
            transparent: true, 
            opacity: intensity,
            side: THREE.DoubleSide
        });
        this.mesh = new THREE.Mesh(this.geometry, this.material);
        this.mesh.rotation.x = Math.PI / 2;
        this.mesh.position.y = y;
        this.speed = speed;
        this.active = true;
    }
    
    update(dt) {
        this.mesh.position.y += this.speed * dt;
        this.material.opacity *= 0.96; // fade as it travels
        if (this.material.opacity < 0.01) {
            this.active = false;
        }
    }
}
