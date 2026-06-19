attribute vec3 aTarget;       // target formation position
attribute float aRandom;      // per-particle random seed
uniform float uProgress;      // 0.0 = current, 1.0 = target
uniform float uTime;
uniform float uPointSize;

varying float vAlpha;
varying float vRandom;

void main() {
    // Smooth morph between current position and target
    vec3 morphed = mix(position, aTarget, uProgress);
    
    // Add organic float noise
    morphed.x += sin(uTime * 0.5 + aRandom * 6.28) * 0.02;
    morphed.y += cos(uTime * 0.7 + aRandom * 4.13) * 0.02;
    morphed.z += sin(uTime * 0.3 + aRandom * 5.17) * 0.02;
    
    vec4 mvPos = modelViewMatrix * vec4(morphed, 1.0);
    gl_PointSize = uPointSize * (300.0 / -mvPos.z);
    gl_Position = projectionMatrix * mvPos;
    
    vAlpha = 0.6 + 0.4 * sin(uTime * 2.0 + aRandom * 6.28);
    vRandom = aRandom;
}
