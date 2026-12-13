import { useCallback } from 'react';
import { formatDelay } from '../utils/format';

export const DELAY_ALERT_CLASSES = ['bg-red-50', 'text-red-900', 'font-semibold', 'shadow-[inset_4px_0_0_0_#dc2626]'];

export function isDelayAlert(delaySeconds: number | null | undefined, thresholdSeconds: number | null | undefined): boolean {
  return thresholdSeconds !== null && thresholdSeconds !== undefined && (delaySeconds ?? 0) > thresholdSeconds;
}

export function useDelayHighlightRef<T extends HTMLElement>(
  delaySeconds: number | null | undefined,
  thresholdSeconds: number | null | undefined,
) {
  return useCallback(
    (node: T | null) => {
      if (!node || !isDelayAlert(delaySeconds, thresholdSeconds)) {
        return;
      }

      const previousTitle = node.title;
      node.classList.add(...DELAY_ALERT_CLASSES);
      node.dataset.delayAlert = 'true';
      node.title = `Opóźnienie ${formatDelay(delaySeconds)} przekracza Twój próg ${thresholdSeconds} s`;

      return () => {
        node.classList.remove(...DELAY_ALERT_CLASSES);
        delete node.dataset.delayAlert;
        node.title = previousTitle;
      };
    },
    [delaySeconds, thresholdSeconds],
  );
}
