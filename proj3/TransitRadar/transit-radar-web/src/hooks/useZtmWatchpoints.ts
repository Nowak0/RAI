import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { transitApi } from '../api/transitApi';
import { selectIsAuthenticated, useAuthStore } from '../stores/authStore';
import type { CreateWatchpointInput, WatchpointFormValues } from '../types/transit';
import { DEPARTURES_REFRESH_MS } from './useZtmQueries';

export const WATCHPOINTS_QUERY_KEY = ['watchpoints'] as const;

export function useZtmWatchpoints() {
  const queryClient = useQueryClient();
  const isAuthenticated = useAuthStore(selectIsAuthenticated);
  const userId = useAuthStore((state) => state.user?.id ?? null);

  const invalidate = () => queryClient.invalidateQueries({ queryKey: WATCHPOINTS_QUERY_KEY });

  const watchpointsQuery = useQuery({
    queryKey: [...WATCHPOINTS_QUERY_KEY, userId],
    queryFn: ({ signal }) => transitApi.getWatchpoints(signal),
    enabled: isAuthenticated,
    refetchInterval: DEPARTURES_REFRESH_MS,
  });

  const createMutation = useMutation({
    mutationFn: (input: CreateWatchpointInput) => transitApi.createWatchpoint(input),
    onSuccess: invalidate,
  });

  const updateMutation = useMutation({
    mutationFn: ({ id, values }: { id: string; values: WatchpointFormValues }) =>
      transitApi.updateWatchpoint(id, values),
    onSuccess: invalidate,
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => transitApi.deleteWatchpoint(id),
    onSuccess: invalidate,
  });

  return { watchpointsQuery, createMutation, updateMutation, deleteMutation };
}
