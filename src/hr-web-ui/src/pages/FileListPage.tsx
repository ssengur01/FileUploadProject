import { useQuery } from '@tanstack/react-query';
import { filesApi } from '../api/client';
import { Download, Trash2, FileText, Eye } from 'lucide-react';
import toast from 'react-hot-toast';
import { useAuth } from '../context/AuthContext';

export default function FileListPage() {
    const { user } = useAuth();
    const { data, isLoading, refetch } = useQuery({
        queryKey: ['myFiles', user?.id],
        queryFn: () => filesApi.getMyFiles(),
        enabled: !!user,
        refetchInterval: 30000,
    });

    const files = data?.data?.data ?? data?.data ?? [];

    const handleView = async (id: string) => {
        try {
            const response = await filesApi.download(id);
            const blob = new Blob([response.data], { type: 'application/pdf' });
            const url = window.URL.createObjectURL(blob);
            window.open(url, '_blank');
            // Revoke after a delay to ensure the browser has time to load it in the new tab
            // Increased to 5s for larger files.
            setTimeout(() => window.URL.revokeObjectURL(url), 5000);
        } catch {
            toast.error('Dosya görüntülenemedi');
        }
    };

    const handleDownload = async (id: string, fileName: string) => {
        try {
            const response = await filesApi.download(id);
            const url = window.URL.createObjectURL(new Blob([response.data]));
            const link = document.createElement('a');
            link.href = url;
            link.setAttribute('download', fileName);
            document.body.appendChild(link);
            link.click();
            link.parentNode?.removeChild(link);
            window.URL.revokeObjectURL(url);
        } catch {
            toast.error('Dosya indirilemedi');
        }
    };

    const handleDelete = async (id: string, name: string) => {
        if (!confirm(`"${name}" silinsin mi?`)) return;
        try {
            await filesApi.delete(id);
            toast.success('Dosya silindi');
            refetch();
        } catch {
            toast.error('Silme başarısız');
        }
    };

    return (
        <div>
            <h1 style={{ marginBottom: 24 }}>Dosyalarım</h1>

            <div className="card">
                {isLoading ? (
                    <p style={{ color: 'var(--text-secondary)' }}>Yükleniyor...</p>
                ) : files.length === 0 ? (
                    <div style={{ textAlign: 'center', padding: 40, color: 'var(--text-secondary)' }}>
                        <FileText size={48} style={{ marginBottom: 12 }} />
                        <p>Henüz dosya yüklemediniz.</p>
                    </div>
                ) : (
                    <div className="table-responsive">
                        <table>
                            <thead>
                                <tr>
                                    <th>Dosya Adı</th>
                                    <th>UniqueId</th>
                                    <th>Boyut</th>
                                    <th>Blockchain</th>
                                    <th>İşlemler</th>
                                </tr>
                            </thead>
                            <tbody>
                                {files.map((f: any) => (
                                    <tr key={f.id}>
                                        <td style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                                            <FileText size={16} color="var(--accent)" /> {f.fileName}
                                        </td>
                                        <td style={{ fontFamily: 'monospace', fontSize: '0.8rem' }}>{f.uniqueId || f.UniqueId}</td>
                                        <td>{((f.fileSizeBytes || f.FileSizeBytes || 0) / 1024).toFixed(1)} KB</td>
                                        <td>
                                            <span className={`badge badge-${(f.blockchainStatus || f.BlockchainStatus || '').toLowerCase() === 'confirmed' ? 'confirmed' : (f.blockchainStatus || f.BlockchainStatus || '').toLowerCase() === 'failed' ? 'failed' : 'pending'}`}>
                                                {(f.blockchainStatus || f.BlockchainStatus || '').toLowerCase() === 'confirmed' ? '✅ Onaylı' : (f.blockchainStatus || f.BlockchainStatus || '').toLowerCase() === 'failed' ? '❌ Hata' : '⏳ Bekliyor'}
                                            </span>
                                        </td>
                                        <td>
                                            <div style={{ display: 'flex', gap: 8 }}>
                                                <button className="btn btn-sm btn-primary" onClick={() => handleView(f.id)} title="Görüntüle">
                                                    <Eye size={14} />
                                                </button>
                                                <button className="btn btn-sm btn-primary" onClick={() => handleDownload(f.id, f.fileName)} title="İndir">
                                                    <Download size={14} />
                                                </button>
                                                <button className="btn btn-sm btn-danger" onClick={() => handleDelete(f.id, f.fileName)} title="Sil">
                                                    <Trash2 size={14} />
                                                </button>
                                            </div>
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                )}
            </div>
        </div>
    );
}
