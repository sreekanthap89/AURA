import * as THREE from 'three';
import { generateSpearFormation } from './formations/spear.js';
import { generateWaveFormation } from './formations/wave.js';
import { generateCoreFormation } from './formations/core.js';
import { generatePulseFormation } from './formations/pulse.js';
import { setupBloom } from './effects/bloom.js';
import { PulseRing } from './effects/rings.js';
import { createAmbientDust } from './effects/particles.js';

const PARTICLE_COUNT = 800;
let scene, camera, renderer, composer, bloomPass;
let particleSystem, particleUniforms;
let ambientDust;
let clock = new THREE.Clock();
let rings = [];

let currentState = 'Idle';
let audioLevels = [];
let targetPositions = generateSpearFormation(PARTICLE_COUNT);
let currentPositions = new Float32Array(PARTICLE_COUNT * 3);
let morphProgress = 0;
let primaryColor = new THREE.Color('#00E5FF');
let secondaryColor = new THREE.Color('#0088FF');

async function init() {
    scene = new THREE.Scene();
    
    camera = new THREE.PerspectiveCamera(45, window.innerWidth / window.innerHeight, 0.1, 100);
    camera.position.z = 12;
    camera.position.y = 2;
    camera.lookAt(0, 0, 0);

    renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true });
    renderer.setSize(window.innerWidth, window.innerHeight);
    renderer.setPixelRatio(window.devicePixelRatio);
    renderer.setClearColor(0x000000, 0); // transparent background
    document.body.appendChild(renderer.domElement);

    const { composer: comp, bloomPass: bp } = setupBloom(renderer, scene, camera);
    composer = comp;
    bloomPass = bp;

    ambientDust = createAmbientDust(200, primaryColor.getHex());
    scene.add(ambientDust);

    // Fetch shaders
    const vertShader = await (await fetch('shaders/particle.vert')).text();
    const fragShader = await (await fetch('shaders/particle.frag')).text();

    const geometry = new THREE.BufferGeometry();
    currentPositions.set(targetPositions);
    geometry.setAttribute('position', new THREE.BufferAttribute(currentPositions, 3));
    geometry.setAttribute('aTarget', new THREE.BufferAttribute(targetPositions, 3));
    
    const randoms = new Float32Array(PARTICLE_COUNT);
    for(let i=0; i<PARTICLE_COUNT; i++) randoms[i] = Math.random();
    geometry.setAttribute('aRandom', new THREE.BufferAttribute(randoms, 1));

    particleUniforms = {
        uColor: { value: primaryColor },
        uColorAlt: { value: secondaryColor },
        uTime: { value: 0 },
        uProgress: { value: 0 },
        uPointSize: { value: 6.0 }
    };

    const material = new THREE.ShaderMaterial({
        uniforms: particleUniforms,
        vertexShader: vertShader,
        fragmentShader: fragShader,
        transparent: true,
        blending: THREE.AdditiveBlending,
        depthWrite: false
    });

    particleSystem = new THREE.Points(geometry, material);
    scene.add(particleSystem);

    window.addEventListener('resize', onWindowResize);

    // Setup global API for WPF
    window.aura = {
        setState: (state) => {
            currentState = state;
            morphProgress = 0;
            switch(state) {
                case 'Idle':
                    targetPositions = generateSpearFormation(PARTICLE_COUNT);
                    break;
                case 'Listening':
                    targetPositions = generateWaveFormation(PARTICLE_COUNT, audioLevels);
                    break;
                case 'Thinking':
                case 'Executing':
                    targetPositions = generateCoreFormation(PARTICLE_COUNT);
                    break;
                case 'Speaking':
                    targetPositions = generatePulseFormation(PARTICLE_COUNT);
                    break;
            }
            particleSystem.geometry.setAttribute('aTarget', new THREE.BufferAttribute(targetPositions, 3));
            
            // Swap current and target positions in buffer so morph progress starts from 0 cleanly
            const currentPosAttr = particleSystem.geometry.getAttribute('position');
            const targetPosAttr = particleSystem.geometry.getAttribute('aTarget');
            for(let i=0; i<PARTICLE_COUNT * 3; i++) {
                // Approximate the morph midway
                currentPosAttr.array[i] = THREE.MathUtils.lerp(currentPosAttr.array[i], targetPosAttr.array[i], particleUniforms.uProgress.value);
            }
            currentPosAttr.needsUpdate = true;
        },
        pulse: () => {
            if (currentState === 'Speaking') {
                const ring = new PulseRing(-2, 5, 0.8, primaryColor.getHex());
                rings.push(ring);
                scene.add(ring.mesh);
            }
        },
        setAudioLevels: (levels) => {
            audioLevels = levels;
            if (currentState === 'Listening') {
                targetPositions = generateWaveFormation(PARTICLE_COUNT, audioLevels);
                particleSystem.geometry.setAttribute('aTarget', new THREE.BufferAttribute(targetPositions, 3));
                particleSystem.geometry.getAttribute('aTarget').needsUpdate = true;
                morphProgress = 1; // Instant update for equalizer
                particleUniforms.uProgress.value = 1.0;
            }
        },
        setColors: (hex, hexAlt) => {
            primaryColor.set(hex);
            secondaryColor.set(hexAlt);
            particleUniforms.uColor.value = primaryColor;
            particleUniforms.uColorAlt.value = secondaryColor;
            ambientDust.material.color.set(primaryColor);
        }
    };

    animate();
}

function onWindowResize() {
    camera.aspect = window.innerWidth / window.innerHeight;
    camera.updateProjectionMatrix();
    renderer.setSize(window.innerWidth, window.innerHeight);
    composer.setSize(window.innerWidth, window.innerHeight);
}

function animate() {
    requestAnimationFrame(animate);
    
    const dt = clock.getDelta();
    const time = clock.getElapsedTime();
    
    if (particleUniforms) {
        particleUniforms.uTime.value = time;
        
        if (morphProgress < 1.0) {
            morphProgress += dt * 2.0; // 0.5s transition
            if (morphProgress > 1.0) morphProgress = 1.0;
            particleUniforms.uProgress.value = morphProgress;
        }

        // State specific animations
        if (currentState === 'Thinking' || currentState === 'Executing') {
            particleSystem.rotation.y += dt * 4.0;
            particleUniforms.uColorAlt.value.setHex(currentState === 'Executing' ? 0xFF6D00 : 0xFFB300); // Amber 
        } else {
            particleSystem.rotation.y = Math.sin(time * 0.5) * 0.2; // Gentle sway
            particleUniforms.uColorAlt.value = secondaryColor;
        }
        
        if (currentState === 'Idle' || currentState === 'Speaking') {
            const scale = 1.0 + Math.sin(time * 2.0) * 0.03;
            particleSystem.scale.set(scale, scale, scale);
        } else {
            particleSystem.scale.set(1, 1, 1);
        }
    }

    ambientDust.rotation.y -= dt * 0.1;

    for (let i = rings.length - 1; i >= 0; i--) {
        const ring = rings[i];
        ring.update(dt);
        if (!ring.active) {
            scene.remove(ring.mesh);
            rings.splice(i, 1);
        }
    }

    composer.render();
}

init();
