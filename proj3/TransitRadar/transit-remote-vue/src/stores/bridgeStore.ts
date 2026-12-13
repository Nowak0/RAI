import { defineStore } from 'pinia';
import { computed, ref, shallowRef } from 'vue';
import type { MapFocusTarget, RadarBridgeProps, RemoteStop } from '../bridge/types';

export const DEFAULT_DELAY_THRESHOLD_SECONDS = 180;

function sameNumbers(a: number[], b: number[]): boolean {
  return a.length === b.length && a.every((value, index) => value === b[index]);
}

export const useBridgeStore = defineStore('radar-bridge', () => {
  const apiBaseUrl = ref('');
  const jwtToken = ref<string | null>(null);
  const isAuthenticated = ref(false);
  const watchedStopIds = shallowRef<number[]>([]);
  const selectedStopId = ref<number | null>(null);
  const focusedVehicleId = ref<number | null>(null);
  const focusTarget = shallowRef<MapFocusTarget | null>(null);
  const delayThresholdSeconds = ref(DEFAULT_DELAY_THRESHOLD_SECONDS);
  const callbacks = shallowRef<Pick<RadarBridgeProps, 'onStopSelect' | 'onWatchStop'>>({});

  const watchedStopIdSet = computed(() => new Set(watchedStopIds.value));

  function apply(props: RadarBridgeProps) {
    apiBaseUrl.value = props.apiBaseUrl.replace(/\/$/, '');
    jwtToken.value = props.jwtToken;
    isAuthenticated.value = props.isAuthenticated ?? Boolean(props.jwtToken);
    selectedStopId.value = props.selectedStopId ?? null;
    focusedVehicleId.value = props.focusedVehicleId ?? null;
    delayThresholdSeconds.value = props.delayThresholdSeconds ?? DEFAULT_DELAY_THRESHOLD_SECONDS;
    callbacks.value = { onStopSelect: props.onStopSelect, onWatchStop: props.onWatchStop };

    const nextWatched = [...(props.watchedStopIds ?? [])].sort((a, b) => a - b);
    if (!sameNumbers(nextWatched, watchedStopIds.value)) {
      watchedStopIds.value = nextWatched;
    }

    const nextFocus = props.focusTarget ?? null;
    if (nextFocus?.requestId !== focusTarget.value?.requestId) {
      focusTarget.value = nextFocus;
    }
  }

  function selectStop(stop: RemoteStop) {
    callbacks.value.onStopSelect?.(stop);
  }

  function watchStop(stop: RemoteStop) {
    callbacks.value.onWatchStop?.(stop);
  }

  return {
    apiBaseUrl,
    jwtToken,
    isAuthenticated,
    watchedStopIds,
    watchedStopIdSet,
    selectedStopId,
    focusedVehicleId,
    focusTarget,
    delayThresholdSeconds,
    apply,
    selectStop,
    watchStop,
  };
});
