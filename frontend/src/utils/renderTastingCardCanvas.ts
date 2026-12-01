export interface TastingCardData {
    drinkName: string;
    imageUrl?: string | null;
    abvPercent: number;
    volumeDisplay: string;
    glassType?: string | null;
    rating?: number;
    notes?: string | null;
    ingredients?: string[];
}

function loadSafeImage(url: string): Promise<HTMLImageElement | null> {
    return new Promise((resolve) => {
        const img = new Image();
        img.crossOrigin = 'anonymous';
        img.onload = () => resolve(img);
        img.onerror = () => resolve(null);
        img.src = url;
    });
}

function drawWrappedText(
    ctx: CanvasRenderingContext2D,
    text: string,
    x: number,
    startY: number,
    maxWidth: number,
    lineHeight: number,
    maxLines: number
): number {
    const words = text.split(/\s+/);
    let line = '';
    let y = startY;
    let linesDrawn = 0;

    for (let i = 0; i < words.length; i++) {
        const testLine = line ? `${line} ${words[i]}` : words[i];
        if (ctx.measureText(testLine).width > maxWidth && line) {
            ctx.fillText(line, x, y);
            linesDrawn++;
            if (linesDrawn >= maxLines) return y + lineHeight;
            line = words[i];
            y += lineHeight;
        } else {
            line = testLine;
        }
    }

    if (line && linesDrawn < maxLines) {
        ctx.fillText(line, x, y);
        y += lineHeight;
    }

    return y;
}

export async function renderTastingCardBlob(card: TastingCardData): Promise<Blob> {
    const W = 1080;
    const H = 1920;
    const canvas = document.createElement('canvas');
    canvas.width = W;
    canvas.height = H;
    const ctx = canvas.getContext('2d');
    if (!ctx) throw new Error('Canvas 2D context unavailable.');

    // 1. Obsidian base + ruby radial glow
    ctx.fillStyle = '#09090b';
    ctx.fillRect(0, 0, W, H);

    const glow = ctx.createRadialGradient(W * 0.5, H * 0.24, 40, W * 0.5, H * 0.24, 620);
    glow.addColorStop(0, 'rgba(127, 17, 28, 0.55)');
    glow.addColorStop(1, 'rgba(9, 9, 11, 0)');
    ctx.fillStyle = glow;
    ctx.fillRect(0, 0, W, H);

    // Subtle outer hairline frame
    ctx.strokeStyle = 'rgba(255, 255, 255, 0.10)';
    ctx.lineWidth = 3;
    ctx.strokeRect(48, 48, W - 96, H - 96);

    // 2. Top Brand Header
    ctx.fillStyle = '#ef4444';
    ctx.font = '800 30px Manrope, system-ui, sans-serif';
    ctx.fillText('DOSE · TASTING CARD', 96, 130);

    // 3. Drink Photo Frame (1:1 centered)
    const imgSize = 680;
    const imgX = (W - imgSize) / 2;
    const imgY = 200;

    ctx.save();
    ctx.beginPath();
    ctx.roundRect(imgX, imgY, imgSize, imgSize, 36);
    ctx.clip();

    const loadedImg = card.imageUrl ? await loadSafeImage(card.imageUrl) : null;
    if (loadedImg) {
        ctx.drawImage(loadedImg, imgX, imgY, imgSize, imgSize);
    } else {
        ctx.fillStyle = '#111114';
        ctx.fillRect(imgX, imgY, imgSize, imgSize);
        ctx.fillStyle = '#dc2626';
        ctx.font = '800 220px "Barlow Condensed", system-ui, sans-serif';
        ctx.textAlign = 'center';
        ctx.fillText(card.drinkName.charAt(0).toUpperCase(), W / 2, imgY + imgSize * 0.62);
        ctx.textAlign = 'left';
    }
    ctx.restore();

    ctx.strokeStyle = 'rgba(255, 255, 255, 0.14)';
    ctx.lineWidth = 2;
    ctx.beginPath();
    ctx.roundRect(imgX, imgY, imgSize, imgSize, 36);
    ctx.stroke();

    // 4. Cocktail Title
    ctx.fillStyle = '#f4f4f5';
    ctx.font = '800 84px "Barlow Condensed", system-ui, sans-serif';
    let cursorY = drawWrappedText(ctx, card.drinkName.toUpperCase(), 96, 980, W - 192, 88, 2);

    // 5. Star Rating + Metrics Strip
    if (card.rating && card.rating > 0) {
        ctx.fillStyle = '#f59e0b';
        ctx.font = '700 42px system-ui, sans-serif';
        const stars = '★'.repeat(card.rating) + '☆'.repeat(Math.max(0, 5 - card.rating));
        ctx.fillText(`${stars}  ${card.rating}/5`, 96, cursorY + 28);
        cursorY += 86;
    }

    ctx.fillStyle = '#a1a1aa';
    ctx.font = '700 34px Manrope, system-ui, sans-serif';
    const metaParts = [`${card.abvPercent.toFixed(1)}% ABV`, card.volumeDisplay];
    if (card.glassType) metaParts.push(card.glassType);
    ctx.fillText(metaParts.join('  ·  '), 96, cursorY + 24);
    cursorY += 90;

    // 6. Compact Recipe / Ingredients
    if (card.ingredients && card.ingredients.length > 0) {
        ctx.fillStyle = '#ef4444';
        ctx.font = '800 26px Manrope, system-ui, sans-serif';
        ctx.fillText('RECIPE', 96, cursorY);
        cursorY += 44;

        ctx.fillStyle = '#d4d4d8';
        ctx.font = '500 30px Manrope, system-ui, sans-serif';
        const recipeLine = card.ingredients.slice(0, 6).join(' · ');
        cursorY = drawWrappedText(ctx, recipeLine, 96, cursorY, W - 192, 42, 3);
        cursorY += 32;
    }

    // 7. Tasting Notes
    if (card.notes && card.notes.trim()) {
        ctx.fillStyle = '#ef4444';
        ctx.font = '800 26px Manrope, system-ui, sans-serif';
        ctx.fillText('TASTING NOTES', 96, cursorY);
        cursorY += 44;

        ctx.fillStyle = '#f4f4f5';
        ctx.font = '500 32px Manrope, system-ui, sans-serif';
        drawWrappedText(ctx, `"${card.notes.trim()}"`, 96, cursorY, W - 192, 46, 4);
    }

    // 8. Footer
    ctx.fillStyle = '#71717a';
    ctx.font = '700 26px Manrope, system-ui, sans-serif';
    ctx.fillText('CRAFTED WITH DOSE · NOCTURNAL BAR TELEMETRY', 96, H - 96);

    return new Promise((resolve, reject) => {
        canvas.toBlob(
            (blob) => {
                if (blob) resolve(blob);
                else reject(new Error('Failed to export PNG blob.'));
            },
            'image/png',
            0.95
        );
    });
}
