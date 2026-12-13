import type { App, Directive } from 'vue';

export interface DelayBadgeValue {
  delay: number | null | undefined;
  threshold: number | null | undefined;
}

export const DELAY_BADGE_ALERT_CLASS = 'tr-delay-badge--alert';
export const DELAY_BADGE_EARLY_CLASS = 'tr-delay-badge--early';

export function isDelayExceeded({ delay, threshold }: DelayBadgeValue): boolean {
  return threshold !== null && threshold !== undefined && (delay ?? 0) > threshold;
}

function paint(element: HTMLElement, value: DelayBadgeValue) {
  const exceeded = isDelayExceeded(value);
  element.classList.add('tr-delay-badge');
  element.classList.toggle(DELAY_BADGE_ALERT_CLASS, exceeded);
  element.classList.toggle(DELAY_BADGE_EARLY_CLASS, !exceeded && (value.delay ?? 0) < -60);

  if (exceeded) {
    element.dataset.delayAlert = 'true';
    element.title = `Opóźnienie ${value.delay} s przekracza próg ${value.threshold} s`;
  } else {
    delete element.dataset.delayAlert;
    element.removeAttribute('title');
  }
}

export const vDelayBadge: Directive<HTMLElement, DelayBadgeValue> = {
  mounted: (element, binding) => paint(element, binding.value),
  updated: (element, binding) => paint(element, binding.value),
  beforeUnmount: (element) => {
    element.classList.remove('tr-delay-badge', DELAY_BADGE_ALERT_CLASS, DELAY_BADGE_EARLY_CLASS);
    delete element.dataset.delayAlert;
  },
};

export const radarDirectivesPlugin = {
  install(app: App) {
    app.directive('delay-badge', vDelayBadge);
  },
};
