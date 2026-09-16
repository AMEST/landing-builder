import type { Block } from '../shared/types';
import type { TKey } from '../i18n';

export interface TemplateDef {
  id: string;
  category: string;
  nameKey: string;
  descriptionKey: string;
  tree: Block;
}

type TranslateFn = (key: TKey) => string;

/** Маркер перевода внутри строк: {{t:heroFullscreen.heading}} → ключ tpl.heroFullscreen.heading */
const MARKER = /\{\{t:([\w.]+)\}\}/g;

function resolveText(value: string, t: TranslateFn): string {
  return value.replace(MARKER, (_match, key: string) => t(`tpl.${key}` as TKey));
}

function resolveValue(value: unknown, t: TranslateFn): unknown {
  if (typeof value === 'string') return resolveText(value, t);
  if (Array.isArray(value)) return value.map((item) => resolveValue(item, t));
  if (value && typeof value === 'object') {
    return Object.fromEntries(
      Object.entries(value as Record<string, unknown>).map(([key, item]) => [key, resolveValue(item, t)]),
    );
  }
  return value;
}

/** Заменяет маркеры {{t:key}} на текст текущего языка во всём дереве шаблона. */
export function resolveTemplateTree(node: Block, t: TranslateFn): Block {
  return {
    ...node,
    props: resolveValue(node.props, t) as Record<string, unknown>,
    children: node.children?.map((child) => resolveTemplateTree(child, t)),
  };
}

function s(type: string, props: Record<string, unknown>, children?: Block[]): Block {
  return { id: `tpl_${type}_${Math.random().toString(36).slice(2, 8)}`, type, props, children };
}

/* ─────────────────────────── 1. HERO SECTIONS ─────────────────────────── */

const heroFullscreenMedia = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'center',
  background: '#111827', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '100', heightUnit: 'vh', maxWidth: '1200',
}, [
  s('heading', { text: '{{t:heroFullscreen.heading}}', level: 1, align: 'center', color: '#ffffff' }),
  s('text', {
    html: '<p>{{t:heroFullscreen.subtitle}}</p>',
    align: 'center', color: '#d1d5db', bodySize: 18, h2Size: 24, h3Size: 20,
  }),
  s('button', { label: '{{t:heroFullscreen.cta}}', href: '#', variant: 'outline', size: 'lg' }),
]);

const heroSplitScreen = s('section', {
  padding: 'none', horizontalPadding: 'none', contentAlign: 'stretch',
  background: '#ffffff', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '100', heightUnit: 'vh', maxWidth: '1200',
}, [
  s('columns', { gap: 0, ratio: '50/50' }, [
    s('section', {
      padding: 'lg', horizontalPadding: 'lg', contentAlign: 'center',
      background: '#ffffff', backgroundImage: '', backgroundSize: 'cover',
      width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '600',
    }, [
      s('heading', { text: '{{t:heroSplit.heading}}', level: 1, align: 'left', color: '#111827' }),
      s('text', {
        html: '<p>{{t:heroSplit.body}}</p>',
        align: 'left', color: '#6b7280', bodySize: 16, h2Size: 24, h3Size: 20,
      }),
      s('button', { label: '{{t:heroSplit.cta}}', href: '#', variant: 'primary', size: 'md' }),
    ]),
    s('section', {
      padding: 'none', horizontalPadding: 'none', contentAlign: 'center',
      background: '#f3f4f6', backgroundImage: '', backgroundSize: 'cover',
      width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
    }, [
      s('image', { src: '', alt: '{{t:heroSplit.imageAlt}}', width: '100%', radius: 0, align: 'center' }),
    ]),
  ]),
]);

const heroMinimalism = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'center',
  background: '#f9fafb', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '100', heightUnit: 'vh', maxWidth: '1200',
}, [
  s('heading', { text: '{{t:heroMinimal.heading}}', level: 1, align: 'center', color: '#111827' }),
  s('divider', { style: 'solid', color: '#111827' }),
  s('text', {
    html: '<p>{{t:heroMinimal.body}}</p>',
    align: 'center', color: '#6b7280', bodySize: 18, h2Size: 24, h3Size: 20,
  }),
]);

/* ─────────────────────────── 2. TYPOGRAPHY ─────────────────────────── */

const swissDesign = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'stretch',
  background: '#ffffff', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
}, [
  s('columns', { gap: 48, ratio: '30/70' }, [
    s('heading', { text: '{{t:swiss.heading}}', level: 1, align: 'left', color: '#111827' }),
    s('text', {
      html: '<p>{{t:swiss.body1}}</p><p>{{t:swiss.body2}}</p>',
      align: 'left', color: '#374151', bodySize: 16, h2Size: 24, h3Size: 20,
    }),
  ]),
]);

const accentParagraphs = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'stretch',
  background: '#ffffff', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '800',
}, [
  s('heading', { text: '{{t:accent.heading}}', level: 2, align: 'left', color: '#111827' }),
  s('text', {
    html: '<blockquote style="border-left: 4px solid #2563eb; padding-left: 24px; margin: 32px 0; font-size: 24px; line-height: 1.4; color: #1e40af; font-style: italic;">{{t:accent.quote}}</blockquote><p>{{t:accent.body}}</p>',
    align: 'left', color: '#374151', bodySize: 16, h2Size: 24, h3Size: 20,
  }),
  s('text', {
    html: '<ol style="list-style: none; padding: 0; counter-reset: item;"><li style="counter-increment: item; padding: 12px 0; border-bottom: 1px solid #e5e7eb; font-size: 16px;"><span style="color: #2563eb; font-weight: 700; margin-right: 12px;">01</span> {{t:accent.item1}}</li><li style="counter-increment: item; padding: 12px 0; border-bottom: 1px solid #e5e7eb; font-size: 16px;"><span style="color: #2563eb; font-weight: 700; margin-right: 12px;">02</span> {{t:accent.item2}}</li><li style="counter-increment: item; padding: 12px 0; border-bottom: 1px solid #e5e7eb; font-size: 16px;"><span style="color: #2563eb; font-weight: 700; margin-right: 12px;">03</span> {{t:accent.item3}}</li><li style="counter-increment: item; padding: 12px 0; border-bottom: 1px solid #e5e7eb; font-size: 16px;"><span style="color: #2563eb; font-weight: 700; margin-right: 12px;">04</span> {{t:accent.item4}}</li></ol>',
    align: 'left', color: '#374151', bodySize: 16, h2Size: 24, h3Size: 20,
  }),
]);

/* ─────────────────────────── 3. GRID & CARDS ─────────────────────────── */

const minimalistCards = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'center',
  background: '#ffffff', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
}, [
  s('heading', { text: '{{t:flat.heading}}', level: 2, align: 'center', color: '#111827' }),
  s('text', {
    html: '<p style="color: #6b7280; text-align: center; margin-bottom: 48px;">{{t:flat.intro}}</p>',
    align: 'center', color: '#6b7280', bodySize: 16, h2Size: 24, h3Size: 20,
  }),
  s('columns', { gap: 32, ratio: '50/50' }, [
    s('section', {
      padding: 'none', horizontalPadding: 'none', contentAlign: 'stretch',
      background: 'transparent', backgroundImage: '', backgroundSize: 'cover',
      width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
    }, [
      s('image', { src: '', alt: '{{t:flat.service1Alt}}', width: '100%', radius: 0, align: 'left' }),
      s('heading', { text: '{{t:flat.design}}', level: 3, align: 'left', color: '#111827' }),
      s('text', {
        html: '<p>{{t:flat.designBody}}</p>',
        align: 'left', color: '#6b7280', bodySize: 14, h2Size: 24, h3Size: 20,
      }),
    ]),
    s('section', {
      padding: 'none', horizontalPadding: 'none', contentAlign: 'stretch',
      background: 'transparent', backgroundImage: '', backgroundSize: 'cover',
      width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
    }, [
      s('image', { src: '', alt: '{{t:flat.service2Alt}}', width: '100%', radius: 0, align: 'left' }),
      s('heading', { text: '{{t:flat.dev}}', level: 3, align: 'left', color: '#111827' }),
      s('text', {
        html: '<p>{{t:flat.devBody}}</p>',
        align: 'left', color: '#6b7280', bodySize: 14, h2Size: 24, h3Size: 20,
      }),
    ]),
  ]),
]);

const masonryGrid = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'center',
  background: '#ffffff', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
}, [
  s('heading', { text: '{{t:masonry.heading}}', level: 2, align: 'center', color: '#111827' }),
  s('html', {
    raw: `<div style="display: grid; grid-template-columns: repeat(3, 1fr); gap: 16px; margin-top: 32px;">
  <div style="grid-row: span 2; background: #e5e7eb; min-height: 320px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: #9ca3af; font-size: 14px;">{{t:masonry.image1}}</div>
  <div style="background: #e5e7eb; min-height: 150px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: #9ca3af; font-size: 14px;">{{t:masonry.image2}}</div>
  <div style="background: #e5e7eb; min-height: 150px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: #9ca3af; font-size: 14px;">{{t:masonry.image3}}</div>
  <div style="grid-row: span 2; background: #e5e7eb; min-height: 320px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: #9ca3af; font-size: 14px;">{{t:masonry.image4}}</div>
  <div style="background: #e5e7eb; min-height: 150px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: #9ca3af; font-size: 14px;">{{t:masonry.image5}}</div>
  <div style="background: #e5e7eb; min-height: 150px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: #9ca3af; font-size: 14px;">{{t:masonry.image6}}</div>
</div>`,
  }),
]);

const brutalismCards = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'center',
  background: '#fbbf24', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
}, [
  s('heading', { text: '{{t:brutal.heading}}', level: 2, align: 'center', color: '#000000' }),
  s('columns', { gap: 24, ratio: '50/50' }, [
    s('html', {
      raw: `<div style="background: #ffffff; border: 3px solid #000000; box-shadow: 8px 8px 0px #000000; padding: 32px;">
  <h3 style="margin: 0 0 12px; font-size: 24px; font-weight: 900; text-transform: uppercase;">{{t:brutal.card1Title}}</h3>
  <p style="margin: 0; color: #374151; line-height: 1.6;">{{t:brutal.card1Body}}</p>
</div>`,
    }),
    s('html', {
      raw: `<div style="background: #ffffff; border: 3px solid #000000; box-shadow: 8px 8px 0px #000000; padding: 32px;">
  <h3 style="margin: 0 0 12px; font-size: 24px; font-weight: 900; text-transform: uppercase;">{{t:brutal.card2Title}}</h3>
  <p style="margin: 0; color: #374151; line-height: 1.6;">{{t:brutal.card2Body}}</p>
</div>`,
    }),
  ]),
]);

const gradientCards = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'center',
  background: '#f8fafc', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
}, [
  s('heading', { text: '{{t:gradient.heading}}', level: 2, align: 'center', color: '#0f172a' }),
  s('columns', { gap: 24, ratio: 'equal', columns: 3 }, [
    s('html', {
      raw: `<div style="background:#ffffff; border-radius:8px; box-shadow:0 4px 14px rgba(15,23,42,0.08); overflow:hidden;">
  <div style="height:4px; background:linear-gradient(90deg,#6366f1,#22d3ee);"></div>
  <div style="padding:28px 24px;">
    <h3 style="margin:0 0 10px; font-size:18px; font-weight:700; color:#0f172a;">{{t:gradient.card1Title}}</h3>
    <p style="margin:0; color:#475569; line-height:1.6; font-size:15px;">{{t:gradient.card1Body}}</p>
  </div>
</div>`,
    }),
    s('html', {
      raw: `<div style="background:#ffffff; border-radius:8px; box-shadow:0 4px 14px rgba(15,23,42,0.08); overflow:hidden;">
  <div style="height:4px; background:linear-gradient(90deg,#6366f1,#22d3ee);"></div>
  <div style="padding:28px 24px;">
    <h3 style="margin:0 0 10px; font-size:18px; font-weight:700; color:#0f172a;">{{t:gradient.card2Title}}</h3>
    <p style="margin:0; color:#475569; line-height:1.6; font-size:15px;">{{t:gradient.card2Body}}</p>
  </div>
</div>`,
    }),
    s('html', {
      raw: `<div style="background:#ffffff; border-radius:8px; box-shadow:0 4px 14px rgba(15,23,42,0.08); overflow:hidden;">
  <div style="height:4px; background:linear-gradient(90deg,#6366f1,#22d3ee);"></div>
  <div style="padding:28px 24px;">
    <h3 style="margin:0 0 10px; font-size:18px; font-weight:700; color:#0f172a;">{{t:gradient.card3Title}}</h3>
    <p style="margin:0; color:#475569; line-height:1.6; font-size:15px;">{{t:gradient.card3Body}}</p>
  </div>
</div>`,
    }),
  ]),
]);

const rowsCards = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'stretch',
  background: '#ffffff', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
}, [
  s('heading', { text: '{{t:rows.heading}}', level: 2, align: 'center', color: '#0f172a' }),
  s('columns', { gap: 24, ratio: '30/70' }, [
    s('heading', { text: '01', level: 1, align: 'left', color: '#6366f1' }),
    s('section', {
      padding: 'none', horizontalPadding: 'none', contentAlign: 'stretch',
      background: 'transparent', backgroundImage: '', backgroundSize: 'cover',
      width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
    }, [
      s('heading', { text: '{{t:rows.step1Title}}', level: 3, align: 'left', color: '#0f172a' }),
      s('text', {
        html: '<p>{{t:rows.step1Body}}</p>',
        align: 'left', color: '#475569', bodySize: 16, h2Size: 24, h3Size: 20,
      }),
    ]),
  ]),
  s('divider', { style: 'solid', color: '#e2e8f0' }),
  s('columns', { gap: 24, ratio: '30/70' }, [
    s('heading', { text: '02', level: 1, align: 'left', color: '#6366f1' }),
    s('section', {
      padding: 'none', horizontalPadding: 'none', contentAlign: 'stretch',
      background: 'transparent', backgroundImage: '', backgroundSize: 'cover',
      width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
    }, [
      s('heading', { text: '{{t:rows.step2Title}}', level: 3, align: 'left', color: '#0f172a' }),
      s('text', {
        html: '<p>{{t:rows.step2Body}}</p>',
        align: 'left', color: '#475569', bodySize: 16, h2Size: 24, h3Size: 20,
      }),
    ]),
  ]),
  s('divider', { style: 'solid', color: '#e2e8f0' }),
  s('columns', { gap: 24, ratio: '30/70' }, [
    s('heading', { text: '03', level: 1, align: 'left', color: '#6366f1' }),
    s('section', {
      padding: 'none', horizontalPadding: 'none', contentAlign: 'stretch',
      background: 'transparent', backgroundImage: '', backgroundSize: 'cover',
      width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
    }, [
      s('heading', { text: '{{t:rows.step3Title}}', level: 3, align: 'left', color: '#0f172a' }),
      s('text', {
        html: '<p>{{t:rows.step3Body}}</p>',
        align: 'left', color: '#475569', bodySize: 16, h2Size: 24, h3Size: 20,
      }),
    ]),
  ]),
]);

const softCards = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'center',
  background: '#ffffff', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
}, [
  s('heading', { text: '{{t:soft.heading}}', level: 2, align: 'center', color: '#0f172a' }),
  s('columns', { gap: 24, ratio: 'equal', columns: 3 }, [
    s('html', {
      raw: `<div style="background:#f1f5f9; border-radius:12px; padding:28px; text-align:center;">
  <div style="width:52px; height:52px; margin:0 auto 16px; border-radius:50%; background:#6366f1; color:#ffffff; display:flex; align-items:center; justify-content:center; font-weight:700; font-size:20px;">A</div>
  <h3 style="margin:0 0 10px; font-size:18px; font-weight:700; color:#0f172a;">{{t:soft.card1Title}}</h3>
  <p style="margin:0; color:#475569; line-height:1.6; font-size:15px;">{{t:soft.card1Body}}</p>
</div>`,
    }),
    s('html', {
      raw: `<div style="background:#f1f5f9; border-radius:12px; padding:28px; text-align:center;">
  <div style="width:52px; height:52px; margin:0 auto 16px; border-radius:50%; background:#6366f1; color:#ffffff; display:flex; align-items:center; justify-content:center; font-weight:700; font-size:20px;">B</div>
  <h3 style="margin:0 0 10px; font-size:18px; font-weight:700; color:#0f172a;">{{t:soft.card2Title}}</h3>
  <p style="margin:0; color:#475569; line-height:1.6; font-size:15px;">{{t:soft.card2Body}}</p>
</div>`,
    }),
    s('html', {
      raw: `<div style="background:#f1f5f9; border-radius:12px; padding:28px; text-align:center;">
  <div style="width:52px; height:52px; margin:0 auto 16px; border-radius:50%; background:#6366f1; color:#ffffff; display:flex; align-items:center; justify-content:center; font-weight:700; font-size:20px;">C</div>
  <h3 style="margin:0 0 10px; font-size:18px; font-weight:700; color:#0f172a;">{{t:soft.card3Title}}</h3>
  <p style="margin:0; color:#475569; line-height:1.6; font-size:15px;">{{t:soft.card3Body}}</p>
</div>`,
    }),
  ]),
]);

/* ─────────────────────────── 4. GALLERIES ─────────────────────────── */

const carouselEdge = s('section', {
  padding: 'lg', horizontalPadding: 'none', contentAlign: 'center',
  background: '#111827', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1400',
}, [
  s('heading', { text: '{{t:carousel.heading}}', level: 2, align: 'center', color: '#ffffff' }),
  s('html', {
    raw: `<div style="overflow-x: auto; display: flex; gap: 16px; padding: 24px 0; scroll-snap-type: x mandatory; -webkit-overflow-scrolling: touch;">
  <div style="flex: 0 0 70vw; scroll-snap-align: center; background: #374151; min-height: 300px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: #9ca3af; font-size: 14px;">{{t:carousel.slide1}}</div>
  <div style="flex: 0 0 70vw; scroll-snap-align: center; background: #374151; min-height: 300px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: #9ca3af; font-size: 14px;">{{t:carousel.slide2}}</div>
  <div style="flex: 0 0 70vw; scroll-snap-align: center; background: #374151; min-height: 300px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: #9ca3af; font-size: 14px;">{{t:carousel.slide3}}</div>
  <div style="flex: 0 0 70vw; scroll-snap-align: center; background: #374151; min-height: 300px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: #9ca3af; font-size: 14px;">{{t:carousel.slide4}}</div>
</div>`,
  }),
]);

const textImageParallax = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'stretch',
  background: '#ffffff', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
}, [
  s('columns', { gap: 48, ratio: '50/50' }, [
    s('section', {
      padding: 'md', horizontalPadding: 'none', contentAlign: 'stretch',
      background: 'transparent', backgroundImage: '', backgroundSize: 'cover',
      width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
    }, [
      s('heading', { text: '{{t:parallax.heading}}', level: 2, align: 'left', color: '#111827' }),
      s('text', {
        html: '<p>{{t:parallax.body}}</p>',
        align: 'left', color: '#6b7280', bodySize: 16, h2Size: 24, h3Size: 20,
      }),
      s('button', { label: '{{t:parallax.cta}}', href: '#', variant: 'primary', size: 'md' }),
    ]),
    s('section', {
      padding: 'none', horizontalPadding: 'none', contentAlign: 'center',
      background: '#f3f4f6', backgroundImage: '', backgroundSize: 'cover',
      width: '100', widthUnit: '%', height: '400', heightUnit: 'px', maxWidth: '1200',
    }, [
      s('image', { src: '', alt: '{{t:parallax.imageAlt}}', width: '100%', radius: 0, align: 'center' }),
    ]),
  ]),
]);

/* ─────────────────────────── 5. UI ELEMENTS ─────────────────────────── */

const transparentForm = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'center',
  background: '#f9fafb', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '800',
}, [
  s('heading', { text: '{{t:formMinimal.heading}}', level: 2, align: 'center', color: '#111827' }),
  s('html', {
    raw: `<div style="max-width: 480px; margin: 0 auto; display: flex; flex-direction: column; gap: 24px; padding: 48px 0;">
  <div style="border-bottom: 1px solid #d1d5db; padding: 8px 0;">
    <input type="text" placeholder="{{t:formMinimal.name}}" style="width: 100%; border: none; outline: none; background: transparent; font-size: 16px; padding: 8px 0; color: #111827;" />
  </div>
  <div style="border-bottom: 1px solid #d1d5db; padding: 8px 0;">
    <input type="email" placeholder="{{t:formMinimal.email}}" style="width: 100%; border: none; outline: none; background: transparent; font-size: 16px; padding: 8px 0; color: #111827;" />
  </div>
  <div style="border-bottom: 1px solid #d1d5db; padding: 8px 0;">
    <textarea placeholder="{{t:formMinimal.message}}" rows="3" style="width: 100%; border: none; outline: none; background: transparent; font-size: 16px; padding: 8px 0; color: #111827; resize: vertical; font-family: inherit;"></textarea>
  </div>
  <div style="padding-top: 8px; text-align: center;">
    <a href="#" style="display: inline-block; padding: 12px 32px; background: #111827; color: #ffffff; text-decoration: none; font-size: 16px; font-weight: 500; transition: background 0.2s;">{{t:formMinimal.submit}}</a>
  </div>
</div>`,
  }),
]);

const monolithicForm = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'center',
  background: '#ffffff', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '800',
}, [
  s('heading', { text: '{{t:formSolid.heading}}', level: 2, align: 'center', color: '#111827' }),
  s('text', {
    html: '<p style="text-align: center; color: #6b7280; margin-bottom: 32px;">{{t:formSolid.intro}}</p>',
    align: 'center', color: '#6b7280', bodySize: 16, h2Size: 24, h3Size: 20,
  }),
  s('html', {
    raw: `<div style="max-width: 480px; margin: 0 auto; background: #f9fafb; border: 1px solid #e5e7eb; border-radius: 8px; padding: 32px; display: flex; flex-direction: column; gap: 20px;">
  <div>
    <label style="display: block; font-size: 14px; font-weight: 500; color: #374151; margin-bottom: 6px;">{{t:formSolid.nameLabel}}</label>
    <input type="text" placeholder="{{t:formSolid.namePlaceholder}}" style="width: 100%; border: 1px solid #d1d5db; border-radius: 6px; padding: 10px 14px; font-size: 15px; outline: none; background: #ffffff; box-sizing: border-box;" />
  </div>
  <div>
    <label style="display: block; font-size: 14px; font-weight: 500; color: #374151; margin-bottom: 6px;">{{t:formSolid.emailLabel}}</label>
    <input type="email" placeholder="{{t:formSolid.emailPlaceholder}}" style="width: 100%; border: 1px solid #d1d5db; border-radius: 6px; padding: 10px 14px; font-size: 15px; outline: none; background: #ffffff; box-sizing: border-box;" />
  </div>
  <div>
    <label style="display: block; font-size: 14px; font-weight: 500; color: #374151; margin-bottom: 6px;">{{t:formSolid.messageLabel}}</label>
    <textarea placeholder="{{t:formSolid.messagePlaceholder}}" rows="4" style="width: 100%; border: 1px solid #d1d5db; border-radius: 6px; padding: 10px 14px; font-size: 15px; outline: none; background: #ffffff; resize: vertical; font-family: inherit; box-sizing: border-box;"></textarea>
  </div>
  <button style="width: 100%; padding: 12px; background: #2563eb; color: #ffffff; border: none; border-radius: 6px; font-size: 16px; font-weight: 500; cursor: pointer; transition: background 0.2s;">{{t:formSolid.submit}}</button>
</div>`,
  }),
]);

/* ─────────────────────────── EXPORT ─────────────────────────── */

export const templateCategories = [
  { id: 'hero', nameKey: 'templates.cat.hero' },
  { id: 'typography', nameKey: 'templates.cat.typography' },
  { id: 'cards', nameKey: 'templates.cat.cards' },
  { id: 'gallery', nameKey: 'templates.cat.gallery' },
  { id: 'forms', nameKey: 'templates.cat.forms' },
];

export const templates: TemplateDef[] = [
  { id: 'hero-fullscreen', category: 'hero', nameKey: 'templates.heroFullscreen.name', descriptionKey: 'templates.heroFullscreen.desc', tree: heroFullscreenMedia },
  { id: 'hero-split', category: 'hero', nameKey: 'templates.heroSplit.name', descriptionKey: 'templates.heroSplit.desc', tree: heroSplitScreen },
  { id: 'hero-minimal', category: 'hero', nameKey: 'templates.heroMinimal.name', descriptionKey: 'templates.heroMinimal.desc', tree: heroMinimalism },
  { id: 'typo-swiss', category: 'typography', nameKey: 'templates.swiss.name', descriptionKey: 'templates.swiss.desc', tree: swissDesign },
  { id: 'typo-accent', category: 'typography', nameKey: 'templates.accent.name', descriptionKey: 'templates.accent.desc', tree: accentParagraphs },
  { id: 'cards-flat', category: 'cards', nameKey: 'templates.flatCards.name', descriptionKey: 'templates.flatCards.desc', tree: minimalistCards },
  { id: 'cards-masonry', category: 'cards', nameKey: 'templates.masonry.name', descriptionKey: 'templates.masonry.desc', tree: masonryGrid },
  { id: 'cards-brutal', category: 'cards', nameKey: 'templates.brutal.name', descriptionKey: 'templates.brutal.desc', tree: brutalismCards },
  { id: 'cards-gradient', category: 'cards', nameKey: 'templates.gradientCards.name', descriptionKey: 'templates.gradientCards.desc', tree: gradientCards },
  { id: 'cards-rows', category: 'cards', nameKey: 'templates.rowsCards.name', descriptionKey: 'templates.rowsCards.desc', tree: rowsCards },
  { id: 'cards-soft', category: 'cards', nameKey: 'templates.softCards.name', descriptionKey: 'templates.softCards.desc', tree: softCards },
  { id: 'gallery-carousel', category: 'gallery', nameKey: 'templates.carousel.name', descriptionKey: 'templates.carousel.desc', tree: carouselEdge },
  { id: 'gallery-parallax', category: 'gallery', nameKey: 'templates.parallax.name', descriptionKey: 'templates.parallax.desc', tree: textImageParallax },
  { id: 'form-minimal', category: 'forms', nameKey: 'templates.formMinimal.name', descriptionKey: 'templates.formMinimal.desc', tree: transparentForm },
  { id: 'form-solid', category: 'forms', nameKey: 'templates.formSolid.name', descriptionKey: 'templates.formSolid.desc', tree: monolithicForm },
];
