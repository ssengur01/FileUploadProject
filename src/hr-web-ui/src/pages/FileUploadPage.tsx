import { useCallback, useState, useEffect } from 'react';
import { useDropzone } from 'react-dropzone';
import { filesApi } from '../api/client';
import { useQueryClient } from '@tanstack/react-query';
import toast from 'react-hot-toast';
import { Upload, FileX, Loader2, CheckCircle2 } from 'lucide-react';

interface UploadTask {
    id: string;
    fileName: string;
    fileSize: number;
    file?: File; // Sadece aktif yükleme sırasında var, localStorage'a kaydedilmez
    progress: number;
    status: 'uploading' | 'success' | 'error' | 'interrupted';
    error?: string;
}

const STORAGE_KEY = 'hr_upload_tasks';

export default function FileUploadPage() {
    const [tasks, setTasks] = useState<UploadTask[]>(() => {
        const saved = localStorage.getItem(STORAGE_KEY);
        if (saved) {
            try {
                const parsed = JSON.parse(saved);
                // Eğer sayfa yenilendiyse ve durum 'uploading' kalmışsa 'interrupted' olarak işaretle
                return parsed.map((t: UploadTask) => 
                    t.status === 'uploading' ? { ...t, status: 'interrupted', error: 'Sayfa yenilendi' } : t
                );
            } catch {
                return [];
            }
        }
        return [];
    });

    const queryClient = useQueryClient();

    // Tasklar değiştikçe localStorage'ı güncelle
    useEffect(() => {
        const serializableTasks = tasks.map(({ file, ...rest }) => rest);
        localStorage.setItem(STORAGE_KEY, JSON.stringify(serializableTasks));
    }, [tasks]);

    const onDrop = useCallback(async (acceptedFiles: File[]) => {
        if (acceptedFiles.length === 0) return;

        const newTasks: UploadTask[] = acceptedFiles.map(file => ({
            id: Math.random().toString(36).substr(2, 9),
            fileName: file.name,
            fileSize: file.size,
            file,
            progress: 0,
            status: 'uploading'
        }));

        setTasks(prev => [...newTasks, ...prev]);

        // Her dosyayı paralel olarak yükle
        newTasks.forEach(async (task) => {
            if (!task.file) return;
            
            try {
                // Simüle progress
                const interval = setInterval(() => {
                    setTasks(prev => prev.map(t =>
                        t.id === task.id ? { ...t, progress: Math.min(t.progress + 10, 95) } : t
                    ));
                }, 200);

                await filesApi.upload(task.file);

                clearInterval(interval);
                setTasks(prev => prev.map(t =>
                    t.id === task.id ? { ...t, progress: 100, status: 'success', file: undefined } : t
                ));

                toast.success(`"${task.fileName}" yüklendi.`);
                queryClient.invalidateQueries({ queryKey: ['myFiles'] });
            } catch (err: any) {
                const errors = err.response?.data?.errors || err.response?.data?.Errors;
                const errorMessage = Array.isArray(errors) && errors.length > 0
                    ? errors[0]
                    : (err.response?.data?.message || err.message || 'Yükleme başarısız');

                const lowerMessage = String(errorMessage).toLowerCase();
                const isDuplicate = lowerMessage.includes('zaten mevcut') || lowerMessage.includes('already exists');

                setTasks(prev => prev.map(t =>
                    t.id === task.id ? {
                        ...t,
                        status: 'error',
                        error: errorMessage,
                        file: undefined
                    } : t
                ));

                if (isDuplicate) {
                    toast(errorMessage, {
                        icon: 'ℹ️',
                        duration: 6000,
                        style: {
                            borderRadius: '10px',
                            background: '#1f2937',
                            color: '#fff',
                            border: '1px solid #f59e0b',
                            fontWeight: '500',
                            padding: '12px'
                        },
                    });
                } else {
                    toast.error(`"${task.fileName}" yüklenemedi!`);
                }
            }
        });
    }, [queryClient]);

    const { getRootProps, getInputProps, isDragActive } = useDropzone({
        onDrop,
        accept: { 'application/pdf': ['.pdf'] },
        maxFiles: 120,
    });

    const isUploadingAny = tasks.some(t => t.status === 'uploading');

    const handleClearList = () => {
        setTasks([]);
        localStorage.removeItem(STORAGE_KEY);
    };

    return (
        <div className="upload-container">
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 24 }}>
                <h1>PDF Yükleme</h1>
                {tasks.length > 0 && (
                    <button
                        className="btn btn-secondary"
                        onClick={handleClearList}
                        disabled={isUploadingAny}
                    >
                        Listeyi Temizle
                    </button>
                )}
            </div>

            <div className="card" style={{ marginBottom: 24 }}>
                <div {...getRootProps()} className={`dropzone ${isDragActive ? 'active' : ''} ${isUploadingAny ? 'mini' : ''}`}>
                    <input {...getInputProps()} />
                    <Upload size={isUploadingAny ? 24 : 48} color="var(--accent)" />
                    <p style={{ marginTop: 8 }}>
                        {isDragActive ? 'Dosyaları buraya bırakın...' : 'Dosyalarınızı sürükleyin veya seçin'}
                    </p>
                    {!isUploadingAny && <p style={{ fontSize: '0.8rem', opacity: 0.7, marginTop: 4 }}>Birden fazla PDF seçebilirsiniz (Maks 120 dosya)</p>}
                </div>
            </div>

            {tasks.length > 0 && (
                <div className="upload-list card">
                    <div className="upload-list-header">
                        <h3>Yükleme Geçmişi ({tasks.length})</h3>
                    </div>
                    <div className="upload-items">
                        {tasks.map((task) => (
                            <div key={task.id} className="upload-item">
                                <div className="upload-item-info">
                                    <div className="file-icon">
                                        {task.status === 'uploading' && <Loader2 className="animate-spin" size={20} />}
                                        {task.status === 'success' && <CheckCircle2 size={20} color="#10b981" />}
                                        {task.status === 'error' && <FileX size={20} color="#ef4444" />}
                                        {task.status === 'interrupted' && <FileX size={20} color="#f59e0b" />}
                                    </div>
                                    <div className="file-details">
                                        <div className="file-name">{task.fileName}</div>
                                        <div className="file-meta">
                                            {(task.fileSize / 1024).toFixed(1)} KB
                                            {(task.status === 'error' || task.status === 'interrupted') && <span className="text-error"> — {task.error}</span>}
                                        </div>
                                    </div>
                                    <div className="file-status">
                                        {task.status === 'uploading' ? `%${task.progress}` : task.status}
                                    </div>
                                </div>
                                {task.status === 'uploading' && (
                                    <div className="progress-bar-container">
                                        <div
                                            className="progress-bar-fill"
                                            style={{ width: `${task.progress}%` }}
                                        />
                                    </div>
                                )}
                            </div>
                        ))}
                    </div>
                </div>
            )}
        </div>
    );
}
