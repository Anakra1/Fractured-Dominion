document.querySelectorAll('model-viewer[id]').forEach(viewer => {
  const status = document.querySelector('[data-model-status="' + viewer.id + '"]');
  if (!status) return;
  const ready = () => { status.textContent = '3D model ready — drag to rotate, scroll or pinch to zoom.'; };
  viewer.addEventListener('load', ready);
  viewer.addEventListener('error', () => {
    status.textContent = '3D preview unavailable. You can still view the artwork or download the GLB.';
  });
  customElements.whenDefined('model-viewer').then(() => {
    if (viewer.loaded) ready();
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) viewer.autoRotate = false;
  });
});
