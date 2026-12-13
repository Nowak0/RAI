import { mount } from '@vue/test-utils';
import { defineComponent, h, ref, withDirectives } from 'vue';
import { describe, expect, it } from 'vitest';
import { DELAY_BADGE_ALERT_CLASS, radarDirectivesPlugin, vDelayBadge } from './vDelayBadge';

const BadgeHost = defineComponent({
  props: { delay: { type: Number, default: null }, threshold: { type: Number, default: 180 } },
  setup(props) {
    return () => withDirectives(h('span', 'opóźnienie'), [[vDelayBadge, { delay: props.delay, threshold: props.threshold }]]);
  },
});

describe('v-delay-badge', () => {
  it('wyróżnia element, gdy opóźnienie przekracza próg użytkownika', () => {
    const wrapper = mount(BadgeHost, { props: { delay: 240, threshold: 180 } });

    expect(wrapper.classes()).toContain(DELAY_BADGE_ALERT_CLASS);
    expect(wrapper.attributes('data-delay-alert')).toBe('true');
  });

  it('zdejmuje wyróżnienie po zmianie progu (hook updated)', async () => {
    const wrapper = mount(BadgeHost, { props: { delay: 240, threshold: 180 } });

    await wrapper.setProps({ threshold: 300 });

    expect(wrapper.classes()).not.toContain(DELAY_BADGE_ALERT_CLASS);
    expect(wrapper.attributes('data-delay-alert')).toBeUndefined();
  });

  it('jest rejestrowana globalnie przez wtyczkę', () => {
    const delay = ref(500);
    const wrapper = mount(
      defineComponent({
        directives: {},
        setup: () => () => h('div', [withDirectives(h('b'), [[vDelayBadge, { delay: delay.value, threshold: 60 }]])]),
      }),
      { global: { plugins: [radarDirectivesPlugin] } },
    );

    expect(wrapper.vm.$.appContext.directives['delay-badge']).toBe(vDelayBadge);
    expect(wrapper.find('b').attributes('data-delay-alert')).toBe('true');
  });
});
