import { afterNextRender, DestroyRef, Directive, ElementRef, inject, input, output } from '@angular/core';

/**
 * Emits `reached` when its element scrolls into view (or is already in view when rendered).
 * Put it on a sentinel below a list and render the sentinel only while more can be loaded:
 *
 *   @if (canLoadMore()) { <div appInfiniteScroll (reached)="loadMore()"></div> }
 *
 * Re-rendering the sentinel after each page re-arms it, so a short page that leaves it visible
 * immediately triggers the next load.
 */
@Directive({ selector: '[appInfiniteScroll]' })
export class InfiniteScrollDirective {
  /** How early to trigger, before the sentinel is actually on screen. */
  readonly rootMargin = input('600px');
  readonly reached = output<void>();

  constructor() {
    const element = inject<ElementRef<HTMLElement>>(ElementRef);
    const destroyRef = inject(DestroyRef);

    afterNextRender(() => {
      const observer = new IntersectionObserver(
        (entries) => {
          if (entries.some((entry) => entry.isIntersecting)) this.reached.emit();
        },
        { rootMargin: this.rootMargin() },
      );
      observer.observe(element.nativeElement);
      destroyRef.onDestroy(() => observer.disconnect());
    });
  }
}
