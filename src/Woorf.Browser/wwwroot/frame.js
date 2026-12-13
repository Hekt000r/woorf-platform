const previousGui = new WeakMap();

export function readFrame(app, ...args) {
    const frame = JSON.parse(app.Frame(...args));
    frame.scene.batches.forEach((batch, index) => {
        const bytes = app.OpaqueInstances(index);
        batch.data = new Float32Array(bytes.buffer, bytes.byteOffset, bytes.byteLength / 4);
    });
    const gui = (previousGui.get(app) ?? []).slice(0, frame.gui.count);
    Object.assign(gui, frame.gui.updates);
    previousGui.set(app, gui);
    frame.gui = gui;
    return frame;
}
