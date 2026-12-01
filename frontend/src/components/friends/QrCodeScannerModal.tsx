import React, { useEffect, useId, useRef, useState } from 'react';
import { Html5Qrcode } from 'html5-qrcode';
import { ModalShell } from '@/components/common/ModalShell';

interface QrCodeScannerModalProps {
    isOpen: boolean;
    title?: string;
    subtitle?: string;
    onScan: (rawText: string) => void;
    onClose: () => void;
}

export const QrCodeScannerModal: React.FC<QrCodeScannerModalProps> = ({
    isOpen,
    title = 'SCAN QR CODE',
    subtitle = 'Point your camera at a Dose QR code.',
    onScan,
    onClose,
}) => {
    const rawId = useId();
    const elementId = `dose-qr-reader-${rawId.replace(/:/g, '')}`;
    const [cameraError, setCameraError] = useState<string | null>(null);
    const scannerRef = useRef<Html5Qrcode | null>(null);
    const hasScannedRef = useRef(false);

    useEffect(() => {
        if (!isOpen) return;

        hasScannedRef.current = false;
        let isCancelled = false;

        const startScanner = async () => {
            if (!isCancelled) {
                setCameraError(null);
            }
            try {
                const scanner = new Html5Qrcode(elementId);
                scannerRef.current = scanner;

                await scanner.start(
                    { facingMode: 'environment' },
                    { fps: 10, qrbox: { width: 220, height: 220 } },
                    (decodedText) => {
                        if (hasScannedRef.current || isCancelled) return;
                        hasScannedRef.current = true;
                        onScan(decodedText);
                        onClose();
                    },
                    () => {
                        // Ignore per-frame decode misses
                    }
                );
            } catch {
                if (!isCancelled) {
                    setCameraError(
                        'Unable to access camera. Check browser camera permissions or enter the code manually.'
                    );
                }
            }
        };

        const timer = window.setTimeout(() => {
            void startScanner();
        }, 120);

        return () => {
            isCancelled = true;
            window.clearTimeout(timer);
            const active = scannerRef.current;
            scannerRef.current = null;
            if (active) {
                active
                    .stop()
                    .then(() => active.clear())
                    .catch(() => {
                        // Ignore cleanup error if scanner never started
                    });
            }
        };
    }, [isOpen, elementId, onScan, onClose]);

    return (
        <ModalShell
            isOpen={isOpen}
            onClose={onClose}
            title={title}
            subtitle={subtitle}
            maxWidthClass="sm:max-w-md"
        >
            <div className="p-5">
                {cameraError ? (
                    <div className="rounded-xl bg-[#0c0c0f] border border-red-500/30 p-4 text-center space-y-2">
                        <p className="text-xs font-semibold text-red-300">{cameraError}</p>
                    </div>
                ) : (
                    <div className="rounded-xl overflow-hidden bg-[#0c0c0f] border border-white/10">
                        <div id={elementId} className="w-full min-h-[260px]" />
                    </div>
                )}
            </div>
        </ModalShell>
    );
};
