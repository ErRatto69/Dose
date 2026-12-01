import React from 'react';
import {
    PolarAngleAxis,
    PolarGrid,
    Radar,
    RadarChart,
    ResponsiveContainer,
} from 'recharts';
import type { TasteProfile } from '@/types';

interface TasteRadarChartProps {
    profile: TasteProfile;
    compact?: boolean;
}

export const TasteRadarChart: React.FC<TasteRadarChartProps> = ({ profile, compact = false }) => {
    const data = [
        { axis: 'Sweet', value: profile.sweet },
        { axis: 'Sour', value: profile.sour },
        { axis: 'Bitter', value: profile.bitter },
        { axis: 'Boozy', value: profile.boozy },
        { axis: 'Fresh', value: profile.refreshing },
    ];

    return (
        <div className="rounded-2xl bg-[#0c0c0f] border border-white/[0.08] p-4">
            <div className="flex items-center justify-between mb-2">
                <span className="text-xs font-bold text-zinc-300">Taste Radar</span>
                <span className="text-[11px] text-zinc-500">5-Axis Aromatic Profile</span>
            </div>
            <div className={compact ? 'h-44 w-full' : 'h-56 w-full'}>
                <ResponsiveContainer width="100%" height="100%">
                    <RadarChart cx="50%" cy="50%" outerRadius="72%" data={data}>
                        <PolarGrid stroke="rgba(255,255,255,0.12)" />
                        <PolarAngleAxis
                            dataKey="axis"
                            tick={{ fill: '#a1a1aa', fontSize: 11, fontWeight: 700 }}
                        />
                        <Radar
                            name="Taste"
                            dataKey="value"
                            stroke="#ef4444"
                            strokeWidth={2}
                            fill="#dc2626"
                            fillOpacity={0.28}
                        />
                    </RadarChart>
                </ResponsiveContainer>
            </div>
        </div>
    );
};
