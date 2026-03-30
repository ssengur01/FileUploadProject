import { useState, useEffect } from 'react';
import { metadataApi, filesApi } from '../api/client';
import { Search, FileText, Download, Eye, X, ExternalLink } from 'lucide-react';
import toast from 'react-hot-toast';

export default function SearchPage() {
    const [query, setQuery] = useState('');
    const [results, setResults] = useState<any[]>([]);
    const [loading, setLoading] = useState(false);
    const [selectedResult, setSelectedResult] = useState<any>(null);
    const [previewUrl, setPreviewUrl] = useState<string | null>(null);
    const [pdfLoading, setPdfLoading] = useState(false);
    const [summaries, setSummaries] = useState<{ [key: string]: string }>({});
    const [summaryLoading, setSummaryLoading] = useState<{ [key: string]: boolean }>({});
    const [expandedSummaries, setExpandedSummaries] = useState<{ [key: string]: boolean }>({});



    useEffect(() => {
        const timer = setTimeout(() => {
            if (query.trim().length > 2) {
                performSearch();
            } else {
                setResults([]);
            }
        }, 500);

        return () => clearTimeout(timer);
    }, [query]);

    const performSearch = async () => {
        setLoading(true);
        try {
            const { data } = await metadataApi.search(query);
            // Backend now returns Result<List<ElasticSearchResultDto>>
            const searchData = data.data ?? data ?? [];
            setResults(searchData);
        } catch {
            setResults([]);
        } finally {
            setLoading(false);
        }
    };

    const handleDownload = async (id: string, fileName: string) => {
        if (!id) {
            toast.error('Dosya ID bulunamadı');
            return;
        }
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

    const openPdf = async (id: string, pageNumber?: number) => {
        if (!id) {
            toast.error('Görüntüleme için dosya kimliği eksik.');
            return;
        }

        setPdfLoading(true);

        try {
            const response = await filesApi.download(id);
            const blob = new Blob([response.data], { type: 'application/pdf' });
            const blobUrl = window.URL.createObjectURL(blob);

            // PDF Deep Linking: Sayfa numarasını hash olarak ekle
            // Iframe içinde key prop kullanarak yenilenmeyi tetikliyoruz
            const finalUrl = pageNumber ? `${blobUrl}#page=${pageNumber}` : blobUrl;

            setPreviewUrl(finalUrl);
            setSelectedResult(null); // Detay modalı açıksa kapat

        } catch (error) {
            console.error('PDF açma hatası:', error);
            toast.error('Dosya sunucudan çekilemedi. Lütfen tekrar deneyin.');
        } finally {
            setPdfLoading(false);
        }
    };

    const closePreview = () => {
        if (previewUrl) {
            const baseBlobUrl = previewUrl.split('#')[0];
            window.URL.revokeObjectURL(baseBlobUrl);
        }
        setPreviewUrl(null);
    };

    const fetchSummary = async (uniqueId: string, rowKey: string) => {
        // Zaten varsa ve açıksa kapat, kapalıysa aç
        if (expandedSummaries[rowKey]) {
            setExpandedSummaries(prev => ({ ...prev, [rowKey]: false }));
            return;
        }

        // Eğer daha önce bu döküman için özet çekildiyse ama bu satır kapalıysa sadece aç
        if (summaries[uniqueId]) {
            setExpandedSummaries(prev => ({ ...prev, [rowKey]: true }));
            return;
        }

        setSummaryLoading(prev => ({ ...prev, [rowKey]: true }));
        try {
            const { data } = await metadataApi.summary(uniqueId);
            const summaryText = data.data || data;
            setSummaries(prev => ({ ...prev, [uniqueId]: summaryText }));
            setExpandedSummaries(prev => ({ ...prev, [rowKey]: true }));
        } catch (error) {
            console.error('Özetleme hatası:', error);
            toast.error('Belge özetlenemedi.');
        } finally {
            setSummaryLoading(prev => ({ ...prev, [rowKey]: false }));
        }
    };



    return (
        <div style={{ position: 'relative' }}>
            <h1 style={{ marginBottom: 24 }}>Dosya Arama</h1>

            {/* Global PDF Yükleme Overlay */}
            {pdfLoading && (
                <div className="modal-overlay" style={{ zIndex: 10000, background: 'rgba(0,0,0,0.8)' }}>
                    <div style={{ textAlign: 'center', color: '#fff' }}>
                        <div style={{ border: '4px solid rgba(255,255,255,0.1)', borderTop: '4px solid var(--accent)', borderRadius: '50%', width: 50, height: 50, animation: 'spin 1s linear infinite', margin: '0 auto 20px' }} />
                        <p style={{ fontSize: '1.2rem', fontWeight: 500 }}>PDF Hazırlanıyor...</p>
                        <p style={{ opacity: 0.7, marginTop: 8 }}>Lütfen bekleyin, döküman sayfasını ayarlıyoruz.</p>
                        <style>{`@keyframes spin { 0% { transform: rotate(0deg); } 100% { transform: rotate(360deg); } }`}</style>
                    </div>
                </div>
            )}

            <div className="card">
                <div className="search-bar" style={{ marginBottom: results.length > 0 ? 24 : 0 }}>
                    <Search size={18} color="var(--accent)" />
                    <input
                        placeholder="İçerik, dosya adı, yazar veya UniqueId ile anlık arayın..."
                        value={query}
                        onChange={(e) => setQuery(e.target.value)}
                    />
                </div>

                {loading && (
                    <div style={{ textAlign: 'center', padding: 20 }}>
                        <p style={{ color: 'var(--text-secondary)' }}>ElasticSearch taranıyor...</p>
                    </div>
                )}

                {!loading && results.length > 0 && (
                    <div className="table-responsive">
                        <table>
                            <thead>
                                <tr>
                                    <th>Dosya Adı / Etiketler</th>
                                    <th>Eşleşen İçerik (Sayfa)</th>
                                    <th>Boyut</th>
                                    <th>İşlemler</th>
                                </tr>
                            </thead>
                            <tbody>
                                {results.map((r: any, idx: number) => {
                                    const doc = r.document || r.Document;
                                    const fileId = doc.fileId || doc.FileId;
                                    const fileName = doc.fileName || doc.FileName;
                                    const pageNum = doc.pageNumber || doc.PageNumber;
                                    const tags = doc.tags || doc.Tags || [];
                                    const fileSize = doc.fileSizeBytes || doc.FileSizeBytes || 0;
                                    const uniqueId = doc.uniqueId || doc.UniqueId;
                                    const rowKey = `${uniqueId}-${pageNum}-${idx}`;

                                    return (
                                        <tr key={rowKey}>
                                            <td style={{ verticalAlign: 'top' }}>
                                                <div style={{ display: 'flex', alignItems: 'center', gap: 8, fontWeight: 600 }}>
                                                    <FileText size={16} color="var(--accent)" />
                                                    {fileName}
                                                </div>
                                                <div style={{ display: 'flex', flexWrap: 'wrap', gap: 4, marginTop: 6 }}>
                                                    {tags.map((tag: string) => (
                                                        <span key={tag} className="badge badge-confirmed" style={{ fontSize: '0.65rem', padding: '2px 8px' }}>
                                                            {tag}
                                                        </span>
                                                    ))}
                                                </div>
                                                <div style={{ fontSize: '0.75rem', color: 'var(--text-muted)', marginTop: 6, fontFamily: 'monospace' }}>
                                                    {uniqueId}
                                                </div>
                                            </td>
                                            <td>
                                                <div style={{ marginBottom: 6, fontWeight: 600, fontSize: '0.8rem', color: 'var(--accent)' }}>
                                                    Sayfa: {pageNum}
                                                </div>
                                                {r.highlights && r.highlights.length > 0 ? (
                                                    <div className="snippet-preview">
                                                        {r.highlights.slice(0, 1).map((h: string, i: number) => (
                                                            <div key={i} dangerouslySetInnerHTML={{ __html: `...${h}...` }} />
                                                        ))}
                                                    </div>
                                                ) : (
                                                    <div style={{ color: 'var(--text-muted)', fontSize: '0.85rem', fontStyle: 'italic' }}>
                                                        {doc.subject || doc.Subject || "İçerik eşleşmesi bulundu."}
                                                    </div>
                                                )}
                                            </td>
                                            <td style={{ whiteSpace: 'nowrap' }}>
                                                <div>{(fileSize / 1024).toFixed(1)} KB</div>
                                            </td>
                                            <td>
                                                <div style={{ display: 'flex', flexWrap: 'nowrap', gap: 6 }}>
                                                    <button
                                                        className="btn btn-sm btn-primary"
                                                        onClick={() => fetchSummary(uniqueId, rowKey)}
                                                        disabled={summaryLoading[rowKey]}
                                                        style={{
                                                            padding: '4px 10px',
                                                            fontSize: '0.75rem',
                                                            background: expandedSummaries[rowKey] ? 'var(--success-bg)' : 'linear-gradient(135deg, #6366f1, #a855f7)',
                                                            border: expandedSummaries[rowKey] ? '1px solid var(--accent)' : 'none',
                                                            display: 'flex',
                                                            alignItems: 'center',
                                                            gap: 4,
                                                            transition: 'all 0.2s'
                                                        }}
                                                        title={expandedSummaries[rowKey] ? "Özeti Kapat" : "Yapay Zeka ile Özetle"}
                                                    >
                                                        {summaryLoading[rowKey] ? (
                                                            <div style={{ width: 12, height: 12, border: '2px solid rgba(255,255,255,0.3)', borderTop: '2px solid #fff', borderRadius: '50%', animation: 'spin 1s linear infinite' }} />
                                                        ) : (
                                                            <>
                                                                {expandedSummaries[rowKey] ? <X size={12} /> : '✨'}
                                                                {expandedSummaries[rowKey] ? 'Özeti Kapat' : 'AI Özet'}
                                                            </>
                                                        )}
                                                    </button>

                                                    <button className="btn btn-sm btn-primary" onClick={() => setSelectedResult(r)} title="Detaylı Önizleme">
                                                        <Eye size={14} />
                                                    </button>
                                                    <button className="btn btn-sm btn-primary" onClick={() => openPdf(fileId, pageNum)} title="Bu Sayfayı Aç">
                                                        <ExternalLink size={14} />
                                                    </button>
                                                    <button className="btn btn-sm btn-secondary" onClick={() => handleDownload(fileId, fileName)} title="İndir" style={{ background: 'rgba(255,255,255,0.05)' }}>
                                                        <Download size={14} />
                                                    </button>
                                                </div>

                                                {expandedSummaries[rowKey] && summaries[uniqueId] && (
                                                    <div style={{
                                                        marginTop: 10,
                                                        padding: 12,
                                                        background: 'rgba(99, 102, 241, 0.08)',
                                                        borderRadius: 8,
                                                        borderLeft: '4px solid var(--accent)',
                                                        fontSize: '0.85rem',
                                                        lineHeight: 1.6,
                                                        color: 'var(--text-primary)',
                                                        maxWidth: 450,
                                                        whiteSpace: 'pre-wrap',
                                                        boxShadow: '0 4px 12px rgba(0,0,0,0.1)',
                                                        animation: 'fadeInDown 0.3s ease-out'
                                                    }}>
                                                        <div style={{ fontWeight: 'bold', color: 'var(--accent)', marginBottom: 8, display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                                                            <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
                                                                <span role="img" aria-label="robot">🤖</span> AI Özeti:
                                                            </div>
                                                            <button
                                                                onClick={() => setExpandedSummaries(prev => ({ ...prev, [rowKey]: false }))}
                                                                style={{ background: 'none', border: 'none', color: 'var(--text-muted)', cursor: 'pointer', padding: 2 }}
                                                            >
                                                                <X size={14} />
                                                            </button>
                                                        </div>
                                                        <div style={{ opacity: 0.9 }}>
                                                            {summaries[uniqueId]}
                                                        </div>
                                                        <style>{`
                                                            @keyframes fadeInDown {
                                                                from { opacity: 0; transform: translateY(-10px); }
                                                                to { opacity: 1; transform: translateY(0); }
                                                            }
                                                        `}</style>
                                                    </div>
                                                )}

                                            </td>

                                        </tr>
                                    );
                                })}
                            </tbody>
                        </table>
                    </div>
                )}

                {!loading && results.length === 0 && query.length > 2 && (
                    <div style={{ textAlign: 'center', padding: 40, color: 'var(--text-secondary)' }}>
                        <p>"{query}" ile eşleşen bir sonuç bulunamadı.</p>
                    </div>
                )}
            </div>

            {/* ── Snippet Modal ───────────────────────────────────────────── */}
            {selectedResult && (
                <div className="modal-overlay" onClick={() => setSelectedResult(null)}>
                    <div className="modal-content" onClick={e => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2 style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
                                <FileText color="var(--accent)" />
                                {selectedResult.document?.fileName || selectedResult.Document?.FileName || 'Dosya'}
                            </h2>
                            <button className="btn btn-sm" onClick={() => setSelectedResult(null)} style={{ background: 'none', padding: 4 }}>
                                <X size={20} color="var(--text-secondary)" />
                            </button>
                        </div>
                        <div className="modal-body">
                            {(() => {
                                const doc = selectedResult.document || selectedResult.Document;
                                const fileId = doc?.fileId || doc?.FileId;
                                const pageNum = doc?.pageNumber || doc?.PageNumber;
                                const pageCount = doc?.pageCount || doc?.PageCount;
                                const tags = doc?.tags || doc?.Tags || [];
                                const fileSize = doc?.fileSizeBytes || doc?.FileSizeBytes || 0;
                                const author = doc?.author || doc?.Author;
                                const uniqueId = doc?.uniqueId || doc?.UniqueId;

                                return (
                                    <>
                                        <div style={{ marginBottom: 20 }}>
                                            <span className="highlight-index">Meta Veriler & Etiketler:</span>
                                            <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6, marginBottom: 10 }}>
                                                {tags.map((tag: string) => (
                                                    <span key={tag} className="badge badge-confirmed">
                                                        {tag}
                                                    </span>
                                                ))}
                                            </div>
                                            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 10, fontSize: '0.9rem' }}>
                                                <div><strong>Yazar:</strong> {author || '—'}</div>
                                                <div><strong>UniqueId:</strong> {uniqueId}</div>
                                                <div style={{ color: 'var(--accent)', fontWeight: 'bold' }}><strong>Eşleşen Sayfa:</strong> {pageNum} / {pageCount}</div>
                                                <div><strong>Boyut:</strong> {(fileSize / 1024).toFixed(1)} KB</div>
                                            </div>
                                        </div>

                                        <span className="highlight-index">Sayfa {pageNum} İçindeki Eşleşmeler:</span>
                                        {selectedResult.highlights && selectedResult.highlights.length > 0 ? (
                                            selectedResult.highlights.map((h: string, idx: number) => (
                                                <div key={idx} className="highlight-item">
                                                    <div
                                                        style={{ color: 'var(--text-primary)', fontSize: '0.95rem', lineHeight: 1.6 }}
                                                        dangerouslySetInnerHTML={{ __html: `...${h}...` }}
                                                    />
                                                </div>
                                            ))
                                        ) : (
                                            <p style={{ color: 'var(--text-secondary)' }}>İçerik eşleşmesi bulunamadı.</p>
                                        )}

                                        <div className="modal-footer" style={{ marginTop: 20, padding: 0 }}>
                                            <button className="btn btn-secondary" onClick={() => setSelectedResult(null)} style={{ background: 'rgba(255,255,255,0.05)', color: '#fff' }}>
                                                Kapat
                                            </button>
                                            <button className="btn btn-primary" onClick={() => openPdf(fileId, pageNum)}>
                                                <ExternalLink size={16} /> Sayfaya Git ve Önizle
                                            </button>
                                        </div>
                                    </>
                                );
                            })()}
                        </div>
                    </div>
                </div>
            )}

            {/* ── PDF Preview Modal ────────────────────────────────────────── */}
            {previewUrl && (
                <div className="modal-overlay" style={{ background: 'rgba(0,0,0,0.9)', zIndex: 10001 }} onClick={closePreview}>
                    <div className="modal-content" style={{ width: '90vw', height: '90vh', maxWidth: 'none', display: 'flex', flexDirection: 'column', padding: 0, overflow: 'hidden' }} onClick={e => e.stopPropagation()}>
                        <div className="modal-header" style={{ padding: '12px 20px', background: '#222' }}>
                            <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
                                <FileText color="var(--accent)" />
                                <span style={{ fontWeight: 600 }}>PDF Önizleme</span>
                            </div>
                            <button className="btn" onClick={closePreview} style={{ padding: 4, background: 'none' }}>
                                <X size={24} color="#fff" />
                            </button>
                        </div>
                        <div className="modal-body" style={{ flex: 1, padding: 0, background: '#1a1a1a' }}>
                            <iframe
                                key={previewUrl}
                                src={previewUrl}
                                style={{ width: '100%', height: '100%', border: 'none' }}
                                title="PDF Preview"
                            />
                        </div>
                    </div>
                </div>
            )}
        </div>
    );
}
