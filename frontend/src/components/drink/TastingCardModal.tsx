import React, { useEffect, useState } from 'react';
import { Download, Share2 } from 'lucide-react';
import { ModalShell } from '@/components/common/ModalShell';
import { renderTastingCardBlob, type TastingCardData } from '@/utils/renderTastingCardCanvas';

interface TastingCardModalProps {
    isOpen: boolean;
    onClose: () => void;
    cardData: TastingCardData | null;
}

export const TastingCardModal: React.FC<TastingCardModalProps> = ({
    isOpen,
    onClose,
    cardData,
}) => {
    const [previewUrl, setPreviewUrl] = useState<string | null>(null);
    const [blob, setBlob] = useState<Blob | null>(null);
    const [errorMsg, setErrorMsg] = useState<string | null>(null);

    useEffect(() => {
        if (!isOpen || !cardData) return;

        let activeUrl: string | null = null;
        let cancelled = false;

        renderTastingCardBlob(cardData)
            .then((generatedBlob) => {
                if (cancelled) return;
                activeUrl = URL.createObjectURL(generatedBlob);
                setBlob(generatedBlob);
                setPreviewUrl(activeUrl);
                setErrorMsg(null);
            })
            .catch(() => {
                if (!cancelled) setErrorMsg('Could not render tasting card.');
            });

        return () => {
            cancelled = true;
            if (activeUrl) URL.revokeObjectURL(activeUrl);
        };
    }, [isOpen, cardData]);

    const handleDownload = () => {
        if (!previewUrl || !cardData) return;
        const link = document.createElement('a');
        link.href = previewUrl;
        link.download = `dose-${cardData.drinkName.toLowerCase().replace(/[^a-z0-9]+/g, '-')}.png`;
        link.click();
    };

    const handleShare = async () => {
        if (!blob || !cardData) return;
        const file = new File(
            [blob],
            `dose-${cardData.drinkName.toLowerCase().replace(/[^a-z0-9]+/g, '-')}.png`,
            { type: 'image/png' }
        );
        if (navigator.share && navigator.canShare?.({ files: [file] })) {
            try {
                await navigator.share({
                    title: `${cardData.drinkName} · Dose Tasting Card`,
                    files: [file],
                });
                return;
            } catch {
                // User cancelled or share failed; fallback to download
            }
        }
        handleDownload();
    };

    const canNativeShare =
        typeof navigator !== 'undefined' && typeof navigator.share === 'function';

    return (
        <ModalShell
            isOpen={isOpen}
            onClose={onClose}
            title="TASTING CARD"
            subtitle="9:16 vertical story card ready to share or save."
            maxWidthClass="sm:max-w-md"
        >
            <div className="p-5 space-y-4">
                {errorMsg ? (
                    <div className="p-4 rounded-xl bg-red-500/10 border border-red-500/30 text-xs text-red-300 text-center">
                        {errorMsg}
                    </div>
                ) : previewUrl ? (
                    <div className="mx-auto max-w-[270px] aspect-[9/16] rounded-2xl overflow-hidden border border-white/15 bg-[#09090b] shadow-2xl">
                        <img
                            src={previewUrl}
                            alt={`${cardData?.drinkName ?? 'Cocktail'} 9:16 tasting card`}
                            className="w-full h-full object-contain"
                        />
                    </div>
                ) : (
                    <div className="mx-auto max-w-[270px] aspect-[9/16] rounded-2xl bg-[#0c0c0f] border border-white/[0.08] animate-pulse" />
                )}

                <div className="flex gap-2.5">
                    {canNativeShare && (
                        <button
                            type="button"
                            disabled={!blob}
                            onClick={handleShare}
                            className="flex-1 min-h-[44px] rounded-full bg-red-600 hover:bg-red-500 disabled:opacity-50 text-xs font-extrabold text-white inline-flex items-center justify-center gap-2 dose-press"
                        >
                            <Share2 className="w-4 h-4" aria-hidden="true" />
                            <span>Share Story</span>
                        </button>
                    )}
                    <button
                        type="button"
                        disabled={!previewUrl}
                        onClick={handleDownload}
                        className={`${
                            canNativeShare ? 'px-4' : 'flex-1'
                        } min-h-[44px] rounded-full bg-[#18181d] hover:bg-white/[0.08] border border-white/10 disabled:opacity-50 text-xs font-bold text-white inline-flex items-center justify-center gap-2 dose-press`}
                    >
                        <Download className="w-4 h-4" aria-hidden="true" />
                        <span>Save PNG</span>
                    </button>
                </div>
            </div>
        </ModalShell>
    );
};
