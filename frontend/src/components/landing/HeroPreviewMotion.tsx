import { useEffect, useRef, useState } from 'react';
import { animate, motion, useInView, useReducedMotion } from 'motion/react';

/**
 * Counts a whole number up from 0 to `value` the first time it scrolls into
 * view. Honours reduced-motion by showing the final value immediately. Used in
 * the decorative (aria-hidden) hero preview, so the changing text needs no live
 * region announcement.
 */
export function AnimatedPercent({ value, className }: { value: number; className?: string }) {
  const ref = useRef<HTMLSpanElement>(null);
  const inView = useInView(ref, { once: true, amount: 0.6 });
  const reduceMotion = useReducedMotion();
  const [display, setDisplay] = useState(0);

  useEffect(() => {
    if (!inView) return;
    if (reduceMotion) {
      setDisplay(value);
      return;
    }
    const controls = animate(0, value, {
      duration: 1.2,
      ease: 'easeOut',
      onUpdate: (latest) => setDisplay(Math.round(latest)),
    });
    return () => controls.stop();
  }, [inView, value, reduceMotion]);

  return (
    <span ref={ref} className={className}>
      {display}%
    </span>
  );
}

type StepState = 'done' | 'current' | 'upcoming';

interface ProgressStep {
  label: string;
  state: StepState;
}

const PROGRESS_STEPS: readonly ProgressStep[] = [
  { label: 'Applied', state: 'done' },
  { label: 'In review', state: 'current' },
  { label: 'Interview', state: 'upcoming' },
  { label: 'Decision', state: 'upcoming' },
];

/**
 * The hero preview's four-stage application tracker. The accent fill of each
 * reached stage grows in from the left, staggered, when the tracker enters the
 * viewport (or appears at once under reduced-motion).
 */
export function ApplicationProgress() {
  const ref = useRef<HTMLDivElement>(null);
  const inView = useInView(ref, { once: true, amount: 0.5 });
  const reduceMotion = useReducedMotion();
  const active = inView || reduceMotion;

  let reachedIndex = -1;
  return (
    <div className="lp-progress-track" ref={ref}>
      {PROGRESS_STEPS.map((step) => {
        const isReached = step.state === 'done' || step.state === 'current';
        if (isReached) reachedIndex += 1;
        const fillOrder = reachedIndex;
        return (
          <span
            key={step.label}
            className={`lp-progress-step${step.state === 'current' ? ' lp-progress-step--current' : ''}`}
          >
            {isReached && (
              <motion.span
                className="lp-progress-step__fill"
                initial={{ scaleX: 0 }}
                animate={{ scaleX: active ? 1 : 0 }}
                transition={
                  reduceMotion
                    ? { duration: 0 }
                    : { duration: 0.55, ease: 'easeOut', delay: 0.2 + fillOrder * 0.18 }
                }
              />
            )}
            {step.label}
          </span>
        );
      })}
    </div>
  );
}
