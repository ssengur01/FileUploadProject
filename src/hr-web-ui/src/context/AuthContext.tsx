import { createContext, useContext, useState, useCallback, useEffect, type ReactNode } from 'react';
import { authApi, usersApi } from '../api/client';

interface User {
    id: string;
    email: string;
    firstName: string;
    lastName: string;
    role: string;
}

interface AuthContextType {
    user: User | null;
    token: string | null;
    isAuthenticated: boolean;
    login: (email: string, password: string) => Promise<void>;
    register: (data: { email: string; password: string; firstName: string; lastName: string }) => Promise<void>;
    logout: () => void;
}

const AuthContext = createContext<AuthContextType | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
    const [user, setUser] = useState<User | null>(null);
    const [token, setToken] = useState<string | null>(() => localStorage.getItem('accessToken'));

    const fetchUser = useCallback(async () => {
        try {
            const { data } = await usersApi.getMe();
            // Sadece başarılı sonuçlarda ve veri varsa user state'ini güncelle
            if (data.succeeded && data.data) {
                setUser(data.data);
            } else {
                // Profil henüz oluşmamış olabilir (Race condition), state'i temiz tut
                setUser(null);
            }
        } catch (error) {
            console.error("Profil getirme hatası:", error);
            setUser(null);
        }
    }, []);

    useEffect(() => {
        if (token) fetchUser();
    }, [token, fetchUser]);

    const login = useCallback(async (email: string, password: string) => {
        const { data } = await authApi.login(email, password);
        const accessToken = data.data?.accessToken ?? data.accessToken;
        localStorage.setItem('accessToken', accessToken);
        setToken(accessToken);
    }, []);

    const register = useCallback(async (regData: { email: string; password: string; firstName: string; lastName: string }) => {
        await authApi.register(regData);
    }, []);

    const logout = useCallback(() => {
        localStorage.removeItem('accessToken');
        setToken(null);
        setUser(null);
    }, []);

    return (
        <AuthContext.Provider value={{ user, token, isAuthenticated: !!token, login, register, logout }}>
            {children}
        </AuthContext.Provider>
    );
}

export function useAuth() {
    const ctx = useContext(AuthContext);
    if (!ctx) throw new Error('useAuth must be inside AuthProvider');
    return ctx;
}
