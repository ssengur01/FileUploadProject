import { useEffect, useRef, useCallback } from 'react';
import { HubConnectionBuilder, HubConnection, LogLevel, HttpTransportType, HubConnectionState } from '@microsoft/signalr';
import { useQueryClient } from '@tanstack/react-query';

const HUB_URL = import.meta.env.VITE_HUB_URL || 'http://localhost:5000/hubs/notifications';

export interface BlockchainPayload {
    message: string;
    data: {
        fileId: string;
        uniqueId: string;
        txId: string;
        confirmedAt: string;
        status: string;
    };
}

export function useBlockchainStatus() {
    const connectionRef = useRef<HubConnection | null>(null);
    const queryClient = useQueryClient();
    const shouldKeepAliveRef = useRef<boolean>(true);

    const connect = useCallback(async () => {
        // 1. Durum Kontrolü: Eğer zaten bağlanıyorsa veya bağlıysa dur!
        if (connectionRef.current?.state === HubConnectionState.Connecting ||
            connectionRef.current?.state === HubConnectionState.Connected) {
            return;
        }

        const token = localStorage.getItem('accessToken');
        if (!token) return;

        shouldKeepAliveRef.current = true;

        const connection = new HubConnectionBuilder()
            .withUrl(HUB_URL, {
                accessTokenFactory: () => token,
                skipNegotiation: true,
                transport: HttpTransportType.WebSockets
            })
            .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
            .configureLogging(LogLevel.Information)
            .build();

        connection.on('ReceiveNotification', (payload: BlockchainPayload) => {
            console.log('🔔 Blockchain onayı geldi:', payload);
            
            // Optimistic update to instantly show ✅ Onaylı without waiting for HTTP refetch
            if (payload?.data?.uniqueId) {
                queryClient.setQueryData(['myFiles'], (oldData: any) => {
                    if (!oldData) return oldData;
                    const files = oldData?.data?.data || oldData?.data || [];
                    const newFiles = files.map((f: any) => {
                        const id = f.uniqueId || f.UniqueId;
                        if (id === payload.data.uniqueId) {
                            return { ...f, blockchainStatus: payload.data.status, BlockchainStatus: payload.data.status };
                        }
                        return f;
                    });
                    if (oldData?.data?.data) {
                        return { ...oldData, data: { ...oldData.data, data: newFiles } };
                    }
                    return { ...oldData, data: newFiles };
                });
            }

            // Gecikmeli refetch - Backend DB yazma işleminin bitmesini beklemek için (Race condition'ı engeller)
            setTimeout(() => {
                queryClient.invalidateQueries({ queryKey: ['myFiles'] });
            }, 1500);

            window.dispatchEvent(
                new CustomEvent('blockchain-confirmed', { detail: payload })
            );
        });

        connectionRef.current = connection;

        try {
            await connection.start();
            console.log('✅ SignalR bağlantısı kuruldu');

            if (!shouldKeepAliveRef.current) {
                await connection.stop();
            }
        } catch (err: any) {
            // 2. İptal hatalarını görmezden gel
            if (shouldKeepAliveRef.current && err?.name !== 'AbortError') {
                console.error('❌ SignalR bağlantı hatası:', err);
            }
        }
    }, [queryClient]);

    const disconnect = useCallback(async () => {
        shouldKeepAliveRef.current = false;

        if (connectionRef.current) {
            try {
                // Durum "Connected" veya "Connecting" ise güvenle durdur
                if (connectionRef.current.state !== HubConnectionState.Disconnected) {
                    await connectionRef.current.stop();
                }
            } catch (err) {
                // Durdurma hatasını yut
            } finally {
                connectionRef.current = null;
            }
        }
    }, []);

    useEffect(() => {
        connect();
        return () => {
            disconnect();
        };
    }, [connect, disconnect]);

    return { connection: connectionRef.current };
}
