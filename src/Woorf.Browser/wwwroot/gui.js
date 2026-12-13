export function createGuiRenderer(canvas) {
    const context = canvas.getContext('2d');
    const images = new Map();
    const imageMask = document.createElement('canvas');
    const imageFill = document.createElement('canvas');
    return (commands, width, height) => {
        if (canvas.width !== width) canvas.width = width;
        if (canvas.height !== height) canvas.height = height;
        context.clearRect(0, 0, width, height);
        for (const command of commands) {
            const bounds = command.Bounds, clip = command.Clip, color = command.Color;
            context.save();
            context.beginPath(); context.rect(clip.X,clip.Y,clip.Width,clip.Height); context.clip();
            context.globalAlpha = command.Opacity;
            context.fillStyle = `rgb(${color.R*255},${color.G*255},${color.B*255})`;
            if (command.Gradient && command.Kind !== 'Image') {
                context.fillStyle = gradientStyle(context, command, color, true);
            }
            if (command.Rotation) {
                context.translate(bounds.X+bounds.Width/2,bounds.Y+bounds.Height/2);
                context.rotate(command.Rotation*Math.PI/180);
                context.translate(-bounds.X-bounds.Width/2,-bounds.Y-bounds.Height/2);
            }
            if (command.Kind === 'Rectangle') {
                context.beginPath(); context.roundRect(bounds.X,bounds.Y,bounds.Width,bounds.Height,command.Radius); context.fill();
            } else if (command.Kind === 'Text') drawText(context,command);
            else if (command.Kind === 'Image' && command.Content) {
                if (!images.has(command.Content)) {
                    const image = new Image(); image.src = new URL(command.Content,location.href).href; images.set(command.Content,image);
                }
                const image = images.get(command.Content);
                if (image.complete && image.naturalWidth) {
                    if (command.Gradient) drawGradientImage(context, command, image, imageMask, imageFill);
                    else drawImage(context,command,image);
                }
            }
            context.restore();
        }
    };
}

function gradientStyle(context, command, color, includeOpacity, opacityOnly = false) {
    const { Start, End, Stops } = command.Gradient;
    const bounds = command.GradientBounds;
    const gradient = context.createLinearGradient(bounds.X+Start.X,bounds.Y+Start.Y,bounds.X+End.X,bounds.Y+End.Y);
    for (const stop of Stops) {
        const sample = stop.Color;
        const rgb = opacityOnly ? '0,0,0' : `${sample.R*color.R*255},${sample.G*color.G*255},${sample.B*color.B*255}`;
        gradient.addColorStop(stop.Time,`rgba(${rgb},${includeOpacity ? stop.Opacity : 1})`);
    }
    return gradient;
}

function drawGradientImage(context, command, image, maskCanvas, fillCanvas) {
    const bounds = command.Bounds;
    if (bounds.Width <= 0 || bounds.Height <= 0) return;
    maskCanvas.width = fillCanvas.width = Math.ceil(bounds.Width);
    maskCanvas.height = fillCanvas.height = Math.ceil(bounds.Height);
    const mask = maskCanvas.getContext('2d');
    const fill = fillCanvas.getContext('2d');
    const local = { ...command, Bounds: { ...bounds, X: 0, Y: 0 }, GradientBounds: {
        ...command.GradientBounds, X: command.GradientBounds.X-bounds.X, Y: command.GradientBounds.Y-bounds.Y
    } };
    drawImage(mask,local,image);
    fill.drawImage(maskCanvas,0,0);
    fill.globalCompositeOperation = 'multiply';
    fill.fillStyle = gradientStyle(fill,local,command.Color,false);
    fill.fillRect(0,0,fillCanvas.width,fillCanvas.height);
    fill.globalCompositeOperation = 'destination-in';
    fill.drawImage(maskCanvas,0,0);
    fill.fillStyle = gradientStyle(fill,local,command.Color,true,true);
    fill.fillRect(0,0,fillCanvas.width,fillCanvas.height);
    context.drawImage(fillCanvas,bounds.X,bounds.Y);
}

function drawImage(context,command,image) {
    const b = command.Bounds;
    let sx = Math.max(0,command.ImageOffset.X), sy = Math.max(0,command.ImageOffset.Y);
    let sw = Math.min(command.ImageSize.X > 0 ? command.ImageSize.X : image.naturalWidth,image.naturalWidth-sx);
    let sh = Math.min(command.ImageSize.Y > 0 ? command.ImageSize.Y : image.naturalHeight,image.naturalHeight-sy);
    if (sw <= 0 || sh <= 0 || b.Width <= 0 || b.Height <= 0) return;
    const center = command.SliceCenter;
    if (command.ScaleType === 'Slice' && center?.Width > 0 && center.Height > 0) {
        drawSlicedImage(context, image, b, center, command.SliceScale, sx, sy, sw, sh);
        return;
    }
    let x=b.X, y=b.Y, width=b.Width, height=b.Height;
    if (command.ScaleType === 'Fit') {
        const scale = Math.min(width/sw,height/sh);
        width=sw*scale; height=sh*scale; x+=(b.Width-width)/2; y+=(b.Height-height)/2;
    } else if (command.ScaleType === 'Crop') {
        const scale = Math.max(width/sw,height/sh);
        const cropWidth=width/scale, cropHeight=height/scale;
        sx+=(sw-cropWidth)/2; sy+=(sh-cropHeight)/2; sw=cropWidth; sh=cropHeight;
    } else if (command.ScaleType === 'Tile') {
        const tileWidth=Math.max(1,command.TileSize.X),tileHeight=Math.max(1,command.TileSize.Y);
        context.beginPath(); context.rect(x,y,width,height); context.clip();
        for (let row=y;row<y+height;row+=tileHeight)
            for (let column=x;column<x+width;column+=tileWidth)
                context.drawImage(image,sx,sy,sw,sh,column,row,tileWidth,tileHeight);
        return;
    }
    context.drawImage(image,sx,sy,sw,sh,x,y,width,height);
}

function sliceAxis(start, length, source, destination, scale) {
    const first = Math.min(source, Math.max(0, start));
    const last = Math.max(first, Math.min(source, start + length));
    const borders = first + source - last;
    const ratio = borders > 0 ? Math.min(scale, destination / borders) : 0;
    return [[0, first, last, source],
        [0, first * ratio, Math.max(first * ratio, destination - (source - last) * ratio), destination]];
}

function drawSlicedImage(context, image, bounds, center, scale, sx, sy, sw, sh) {
    const [sourceX, x] = sliceAxis(center.X, center.Width, sw, bounds.Width, scale);
    const [sourceY, y] = sliceAxis(center.Y, center.Height, sh, bounds.Height, scale);
    for (let row = 0; row < 3; row++) {
        for (let column = 0; column < 3; column++) {
            const width = x[column + 1] - x[column], height = y[row + 1] - y[row];
            const imageWidth = sourceX[column + 1] - sourceX[column], imageHeight = sourceY[row + 1] - sourceY[row];
            if (width <= 0 || height <= 0 || imageWidth <= 0 || imageHeight <= 0) continue;
            context.drawImage(image, sx + sourceX[column], sy + sourceY[row], imageWidth, imageHeight,
                bounds.X + x[column], bounds.Y + y[row], width, height);
        }
    }
}

function drawText(context,command) {
    const b = command.Bounds;
    const family = ['Code','RobotoMono'].includes(command.Font) ? 'monospace'
        : ['Garamond','Antique','Bodoni','BodoniItalic'].includes(command.Font) ? 'serif' : 'sans-serif';
    context.font = `${command.Italic ? 'italic ' : ''}${command.Bold ? 'bold ' : ''}${command.TextSize}px ${family}`;
    context.textAlign = command.XAlignment.toLowerCase();
    context.textBaseline = 'top';
    const lines = [];
    for (const paragraph of command.Content.split('\n')) {
        if (!command.Wrapped) { lines.push(paragraph); continue; }
        let line = '';
        for (const word of paragraph.split(' ')) {
            const next = line ? `${line} ${word}` : word;
            if (line && context.measureText(next).width > b.Width) { lines.push(line); line = word; }
            else line = next;
        }
        lines.push(line);
    }
    const lineHeight = command.TextSize*1.2, textHeight = lines.length*lineHeight;
    const x = command.XAlignment === 'Left' ? b.X : command.XAlignment === 'Right' ? b.X+b.Width : b.X+b.Width/2;
    let y = command.YAlignment === 'Top' ? b.Y : command.YAlignment === 'Bottom' ? b.Y+b.Height-textHeight : b.Y+(b.Height-textHeight)/2;
    for (const line of lines) {
        context.fillText(line,x,y);
        const width = context.measureText(line).width;
        const left = command.XAlignment === 'Left' ? x : command.XAlignment === 'Right' ? x-width : x-width/2;
        if (command.Underline) context.fillRect(left,y+command.TextSize,width,Math.max(1,command.TextSize/16));
        if (command.Strikethrough) context.fillRect(left,y+command.TextSize*.55,width,Math.max(1,command.TextSize/16));
        y += lineHeight;
    }
}
