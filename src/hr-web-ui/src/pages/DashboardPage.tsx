import { useAuth } from '../context/AuthContext';
import { useQuery } from '@tanstack/react-query';
import { filesApi, metadataApi } from '../api/client';
import { FileText, Upload, Shield, Users, Activity, Trash2 } from 'lucide-react';
import toast from 'react-hot-toast';
import { Chart as ChartJS, CategoryScale, LinearScale, PointElement, LineElement, Title, Tooltip, Legend, ArcElement, Filler } from 'chart.js';
import { Pie, Line } from 'react-chartjs-2';

// ChartJS bileşenlerini kaydet
ChartJS.register(CategoryScale, LinearScale, PointElement, LineElement, Title, Tooltip, Legend, ArcElement, Filler);

export default function DashboardPage() {
    const { user } = useAuth();

    // Toplam dosya istatistikleri
    const { data: filesData } = useQuery({ 
        queryKey: ['myFiles', user?.id], 
        queryFn: () => filesApi.getMyFiles(),
        enabled: !!user 
    });
    const files = filesData?.data?.data ?? filesData?.data ?? [];
    const totalFiles = files.length;
    const confirmed = files.filter((f: any) => f.blockchainStatus === 'confirmed').length;
    const pending = totalFiles - confirmed;

    // --- Hayalet Veri Temizleme ---
    const handleSyncGhostData = async () => {
        if (!window.confirm("Bu işlem, dosya listesinde bulunmayan tüm hayalet verileri arama motorundan ve metadata veritabanından kalıcı olarak silecektir. Devam etmek istiyor musunuz?")) return;

        try {
            const validUniqueIds = files.map((f: any) => f.uniqueId).filter(Boolean);
            const { data } = await metadataApi.syncGhostData(validUniqueIds);

            if (data.succeeded || data.Succeeded) {
                toast.success('Hayalet veriler başarıyla temizlendi.');
            } else {
                toast.error('Temizleme tamamlandı ama uyarılar olabilir.');
            }
        } catch (error) {
            console.error("Sync Hatası:", error);
            toast.error("Hayalet veri temizleme başarısız.");
        }
    };

    // Analitik Verileri
    const { data: analyticsData, isLoading: analyticsLoading } = useQuery({
        queryKey: ['analytics', user?.id],
        queryFn: () => metadataApi.analytics(),
        enabled: !!user // Sadece kullanıcı yüklendikten sonra çalıştır
    });

    const analytics = analyticsData?.data?.data ?? analyticsData?.data ?? { tagDistribution: {}, monthlyTrends: [] };

    // --- Pasta Grafiği Verisi (Belge Türü Dağılımı) ---
    const tagLabels = Object.keys(analytics.tagDistribution || {});
    const tagDataValues = Object.values(analytics.tagDistribution || {});
    const tagColors = ['#6366f1', '#a855f7', '#ec4899', '#14b8a6', '#f59e0b', '#3b82f6'];

    const pieData = {
        labels: tagLabels.length > 0 ? tagLabels : ['Veri Yok'],
        datasets: [{
            data: tagDataValues.length > 0 ? tagDataValues : [1],
            backgroundColor: tagLabels.length > 0 ? tagColors.slice(0, tagLabels.length) : ['#333'],
            borderWidth: 0,
            hoverOffset: 4
        }]
    };

    const pieOptions = {
        plugins: {
            legend: { position: 'right' as const, labels: { color: '#e8e8f0', usePointStyle: true, padding: 20 } },
            tooltip: { backgroundColor: 'rgba(15, 23, 42, 0.9)', titleColor: '#fff', bodyColor: '#fff', padding: 12, cornerRadius: 8 }
        },
        maintainAspectRatio: false
    };

    // --- Çizgi Grafiği Verisi (Yükleme Trafiği) ---
    const trends = analytics.monthlyTrends || [];
    // Tarihe göre sırala (Eskiden yeniye)
    const sortedTrends = [...trends].sort((a: any, b: any) => new Date(a.date).getTime() - new Date(b.date).getTime());

    const lineData = {
        labels: sortedTrends.map((t: any) => t.date),
        datasets: [{
            label: 'Yüklenen Döküman',
            data: sortedTrends.map((t: any) => t.count),
            borderColor: '#a855f7',
            backgroundColor: 'rgba(168, 85, 247, 0.1)',
            borderWidth: 2,
            pointBackgroundColor: '#6366f1',
            pointBorderColor: '#fff',
            pointHoverBackgroundColor: '#fff',
            pointHoverBorderColor: '#a855f7',
            pointRadius: 4,
            pointHoverRadius: 6,
            fill: true,
            tension: 0.4 // Yumuşak kıvrımlar
        }]
    };

    const lineOptions = {
        responsive: true,
        plugins: {
            legend: { display: false },
            tooltip: { backgroundColor: 'rgba(15, 23, 42, 0.9)', titleColor: '#fff', bodyColor: '#fff', padding: 12, cornerRadius: 8, displayColors: false }
        },
        scales: {
            y: { beginAtZero: true, grid: { color: 'rgba(255, 255, 255, 0.05)' }, ticks: { color: '#8892b0', stepSize: 1 } },
            x: { grid: { display: false }, ticks: { color: '#8892b0', maxRotation: 45, minRotation: 45 } }
        },
        maintainAspectRatio: false
    };

    return (
        <div>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 24 }}>
                <h1>Hoş geldiniz, <span style={{ color: 'var(--accent)' }}>{user?.firstName ?? '...'}</span> 👋</h1>
                <div style={{ display: 'flex', alignItems: 'center', gap: 16 }}>
                    {user?.role === 'Admin' && (
                        <button
                            className="btn btn-sm"
                            onClick={handleSyncGhostData}
                            style={{ background: 'rgba(239, 68, 68, 0.1)', color: '#ef4444', border: '1px solid rgba(239,68,68,0.2)' }}
                            title="ElasticSearch ve Metadata DB'deki öksüz kalmış verileri temizler."
                        >
                            <Trash2 size={16} /> Hayalet Verileri Temizle
                        </button>
                    )}
                    <div style={{ display: 'flex', alignItems: 'center', gap: 8, color: 'var(--text-muted)' }}>
                        <Activity size={18} />
                        <span>Canlı Dashboard</span>
                    </div>
                </div>
            </div>

            {/* İstatistik Kartları */}
            <div className="stats-grid" style={{ marginBottom: 30 }}>
                <div className="card stat-card" style={{ background: 'linear-gradient(145deg, rgba(30,30,46,1) 0%, rgba(35,35,55,1) 100%)', border: '1px solid rgba(136,146,176,0.1)' }}>
                    <FileText size={24} color="var(--accent)" />
                    <div className="stat-value" style={{ fontSize: '2rem' }}>{totalFiles}</div>
                    <div className="stat-label">Toplam Döküman</div>
                </div>
                <div className="card stat-card" style={{ background: 'linear-gradient(145deg, rgba(30,30,46,1) 0%, rgba(35,35,55,1) 100%)', border: '1px solid rgba(136,146,176,0.1)' }}>
                    <Shield size={24} color="var(--success)" />
                    <div className="stat-value" style={{ fontSize: '2rem' }}>{confirmed}</div>
                    <div className="stat-label">Güvenilir (Blockchain)</div>
                </div>
                <div className="card stat-card" style={{ background: 'linear-gradient(145deg, rgba(30,30,46,1) 0%, rgba(35,35,55,1) 100%)', border: '1px solid rgba(136,146,176,0.1)' }}>
                    <Upload size={24} color="var(--warning)" />
                    <div className="stat-value" style={{ fontSize: '2rem' }}>{pending}</div>
                    <div className="stat-label">Blockchain Bekleyen</div>
                </div>
                <div className="card stat-card" style={{ background: 'linear-gradient(145deg, rgba(30,30,46,1) 0%, rgba(35,35,55,1) 100%)', border: '1px solid rgba(136,146,176,0.1)' }}>
                    <Users size={24} color="#ec4899" />
                    <div className="stat-value" style={{ fontSize: '1.5rem', marginTop: 8 }}>
                        {!user ? 'Hazırlanıyor...' : (user.role === 'Employee' ? 'Personel' : (user.role === 'Admin' ? 'Yönetici' : user.role))}
                    </div>
                    <div className="stat-label">Yetki Seviyesi</div>
                </div>
            </div>

            {/* Grafikler */}
            {analyticsLoading ? (
                <div style={{ textAlign: 'center', padding: 40, color: 'var(--text-muted)' }}>
                    <div style={{ width: 40, height: 40, border: '3px solid rgba(99, 102, 241, 0.2)', borderTop: '3px solid var(--accent)', borderRadius: '50%', animation: 'spin 1s linear infinite', margin: '0 auto 16px' }} />
                    Analitik verileri hazırlanıyor...
                </div>
            ) : (
                <div style={{ display: 'grid', gridTemplateColumns: '1fr 2fr', gap: 24, alignItems: 'stretch' }}>

                    {/* Pasta Grafik: Belge Dağılımı */}
                    <div className="card" style={{ display: 'flex', flexDirection: 'column' }}>
                        <div className="card-header" style={{ marginBottom: 20 }}>
                            <h2 style={{ fontSize: '1.2rem', display: 'flex', alignItems: 'center', gap: 8 }}>
                                <span role="img" aria-label="pie">🥧</span> Belge Dağılımı
                            </h2>
                            <p style={{ color: 'var(--text-muted)', fontSize: '0.85rem', marginTop: 4 }}>
                                Yapay zeka etiketlerine göre istatistik
                            </p>
                        </div>
                        <div style={{ flex: 1, position: 'relative', minHeight: 250 }}>
                            <Pie data={pieData} options={pieOptions} />
                        </div>
                    </div>

                    {/* Çizgi Grafik: Yükleme Trafiği */}
                    <div className="card" style={{ display: 'flex', flexDirection: 'column' }}>
                        <div className="card-header" style={{ marginBottom: 20 }}>
                            <h2 style={{ fontSize: '1.2rem', display: 'flex', alignItems: 'center', gap: 8 }}>
                                <span role="img" aria-label="chart">📈</span> Döküman Yükleme Trafiği
                            </h2>
                            <p style={{ color: 'var(--text-muted)', fontSize: '0.85rem', marginTop: 4 }}>
                                Günlük bazda sisteme dahil edilen belgeler
                            </p>
                        </div>
                        <div style={{ flex: 1, position: 'relative', minHeight: 250, padding: '0 10px' }}>
                            <Line data={lineData} options={lineOptions as any} />
                        </div>
                    </div>
                </div>
            )}
        </div>
    );
}
