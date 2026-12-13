import { useEffect, useRef, useState, type ReactNode } from 'react';
import { API_BASE_URL } from '../api/apiClient';
import { useAuthStore } from '../stores/authStore';
import { loadRadarRemote } from './loadRadarRemote';
import type { RadarBridgeProps, RadarMapHandle } from './radarBridge';

type HostedRadarProps = Omit<RadarBridgeProps, 'apiBaseUrl' | 'jwtToken' | 'isAuthenticated'>;

interface VueRadarHostProps extends HostedRadarProps {
  fallback: ReactNode;
}

type RemoteStatus = 'loading' | 'ready' | 'failed';

export function VueRadarHost({ fallback, ...hostedProps }: VueRadarHostProps) {
  const containerRef = useRef<HTMLDivElement>(null);
  const handleRef = useRef<RadarMapHandle | null>(null);
  const token = useAuthStore((state) => state.token);
  const [status, setStatus] = useState<RemoteStatus>('loading');

  const bridgeProps: RadarBridgeProps = {
    ...hostedProps,
    apiBaseUrl: API_BASE_URL,
    jwtToken: token,
    isAuthenticated: Boolean(token),
  };
  const latestPropsRef = useRef(bridgeProps);
  latestPropsRef.current = bridgeProps;

  useEffect(() => {
    let isCancelled = false;

    loadRadarRemote()
      .then(({ mountRadarMap }) => {
        if (isCancelled || !containerRef.current) {
          return;
        }
        handleRef.current = mountRadarMap(containerRef.current, latestPropsRef.current);
        setStatus('ready');
      })
      .catch((error: unknown) => {
        if (!isCancelled) {
          console.warn('Nie udało się załadować mikrofrontendu mapy – używam mapy React.', error);
          setStatus('failed');
        }
      });

    return () => {
      isCancelled = true;
      handleRef.current?.unmount();
      handleRef.current = null;
    };
  }, []);

  useEffect(() => {
    handleRef.current?.update(bridgeProps);
  });

  if (status === 'failed') {
    return <>{fallback}</>;
  }

  return (
    <div className="relative h-full w-full" data-testid="mfe-radar-host" data-mfe-status={status}>
      <div ref={containerRef} className="h-full w-full" />
      {status === 'loading' && (
        <div className="absolute inset-0 flex items-center justify-center rounded-xl bg-slate-100 text-sm text-slate-500">
          Ładowanie mikrofrontendu mapy (Vue)…
        </div>
      )}
    </div>
  );
}
