import { useEffect, useState } from 'react';
import type { BlockRenderProps } from '../../shared/blocks/types';
import { useT } from '../../i18n';

export function SliderRenderer({ props }: BlockRenderProps) {
  const t = useT();
  const images = Array.isArray(props.images) ? (props.images as string[]) : [];
  const autoplay = Boolean(props.autoplay);
  const interval = Number(props.interval ?? 5000);
  const [index, setIndex] = useState(0);

  useEffect(() => {
    if (!autoplay || images.length < 2) return;
    const timer = setInterval(() => setIndex((i) => (i + 1) % images.length), interval);
    return () => clearInterval(timer);
  }, [autoplay, interval, images.length]);

  if (images.length === 0) return <div className="py-8 text-center text-sm text-gray-400">{t('sliderRenderer.empty')}</div>;

  return (
    <div className="relative overflow-hidden rounded-lg">
      <img
        src={images[index]}
        alt={t('sliderRenderer.slide', { count: index + 1 })}
        className="w-full object-cover"
        loading="lazy"
      />
      {images.length > 1 && (
        <div className="absolute bottom-3 left-1/2 flex -translate-x-1/2 gap-1.5">
          {images.map((_, i) => (
            <button
              key={i}
              onClick={() => setIndex(i)}
              className={`h-2 w-2 rounded-full ${i === index ? 'bg-white' : 'bg-white/50'}`}
              aria-label={t('sliderRenderer.slide', { count: i + 1 })}
            />
          ))}
        </div>
      )}
    </div>
  );
}