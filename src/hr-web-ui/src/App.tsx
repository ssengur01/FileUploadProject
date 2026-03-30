import { BrowserRouter, Routes, Route, Navigate, NavLink } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { Toaster } from 'react-hot-toast';
import { AuthProvider, useAuth } from './context/AuthContext';
import { useBlockchainStatus } from './hooks/useBlockchainStatus';
import LoginPage from './pages/LoginPage';
import RegisterPage from './pages/RegisterPage';
import DashboardPage from './pages/DashboardPage';
import FileUploadPage from './pages/FileUploadPage';
import FileListPage from './pages/FileListPage';
import SearchPage from './pages/SearchPage';
import { LayoutDashboard, Upload, FileText, Search, LogOut } from 'lucide-react';
import { useEffect } from 'react';
import toast from 'react-hot-toast';

import './index.css';

const queryClient = new QueryClient({
  defaultOptions: { queries: { retry: 1, staleTime: 30_000 } },
});

function ProtectedRoute({ children }: { children: React.ReactNode }) {
  const { isAuthenticated } = useAuth();
  return isAuthenticated ? <>{children}</> : <Navigate to="/login" replace />;
}

function AppLayout() {
  const { logout, user } = useAuth();

  // SignalR bağlantısı — blockchain onaylarını dinler
  useBlockchainStatus();

  // Blockchain onay event'i geldiğinde toast göster
  useEffect(() => {
    const handler = (e: Event) => {
      const detail = (e as CustomEvent).detail;
      toast.success(detail?.message ?? '✅ Blockchain onayı geldi!', { duration: 5000 });
    };
    window.addEventListener('blockchain-confirmed', handler);
    return () => window.removeEventListener('blockchain-confirmed', handler);
  }, []);

  const links = [
    { to: '/', icon: <LayoutDashboard size={18} />, label: 'Dashboard' },
    { to: '/upload', icon: <Upload size={18} />, label: 'PDF Yükle' },
    { to: '/files', icon: <FileText size={18} />, label: 'Dosyalarım' },
    { to: '/search', icon: <Search size={18} />, label: 'Ara' },
  ];

  return (
    <div className="app-layout">
      <aside className="sidebar">
        <div className="logo">📄 HR File Manager</div>
        {links.map((l) => (
          <NavLink key={l.to} to={l.to} className={({ isActive }) => isActive ? 'active' : ''}>
            {l.icon} {l.label}
          </NavLink>
        ))}
        <div className="spacer" />
        {user && (
          <div style={{ padding: '8px 16px', color: 'var(--text-muted)', fontSize: '0.8rem' }}>
            {user.firstName} {user.lastName}
          </div>
        )}
        <button onClick={logout}><LogOut size={18} /> Çıkış Yap</button>
      </aside>
      <main className="main-content">
        <Routes>
          <Route path="/" element={<DashboardPage />} />
          <Route path="/upload" element={<FileUploadPage />} />
          <Route path="/files" element={<FileListPage />} />
          <Route path="/search" element={<SearchPage />} />
        </Routes>
      </main>
    </div>
  );
}

export default function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <BrowserRouter>
        <AuthProvider>
          <Toaster position="top-right" toastOptions={{ style: { background: '#1a1a2e', color: '#e8e8f0', border: '1px solid rgba(136,146,176,0.15)' } }} />
          <Routes>
            <Route path="/login" element={<LoginPage />} />
            <Route path="/register" element={<RegisterPage />} />
            <Route path="/*" element={<ProtectedRoute><AppLayout /></ProtectedRoute>} />
          </Routes>
        </AuthProvider>
      </BrowserRouter>
    </QueryClientProvider>
  );
}
