import { DOCUMENT } from '@angular/common';
import { afterNextRender, Component, computed, DestroyRef, ElementRef, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { gsap } from 'gsap';
import { ScrollTrigger } from 'gsap/ScrollTrigger';
import { APP_NAME } from '../../core/brand';
import { ThemeService } from '../../core/theme.service';

gsap.registerPlugin(ScrollTrigger);

type TileSize = 'wide' | 'narrow' | 'full';

/**
 * Sizes of the gallery tiles in order: rows pair a wide tile with a narrow one (wide-narrow,
 * then narrow-wide), so each row fills the 12 columns. A tile left alone in the last row spans the
 * whole width. The sizes follow the visible tiles only, so a filter never leaves a hole.
 */
function tileSizes(count: number): TileSize[] {
  return Array.from({ length: count }, (_, i) => {
    if (i === count - 1 && i % 2 === 0) return 'full';
    return i % 4 === 0 || i % 4 === 3 ? 'wide' : 'narrow';
  });
}

type Category = 'Interior' | 'Exterior';

interface Shot {
  /** File stem in public/img/landing: <name>-800.webp and <name>-<large>.webp. */
  name: string;
  large: number;
  width: number;
  height: number;
  alt: string;
  category: Category;
  title: string;
}

interface Pair {
  label: string;
  before: Shot;
  after: Shot;
}

const IMG = '/img/landing';

// Every photograph is an Unsplash stand-in until the studio's own renders replace it (credits in the footer).
const SHOTS = {
  hero: {
    name: 'hero-house-dusk',
    large: 2000,
    width: 2000,
    height: 1556,
    alt: 'A two-storey white house at dusk with lit rooms behind full-height glass',
    category: 'Exterior',
    title: 'House at dusk',
  },
  livingGrey: {
    name: 'living-grey',
    large: 1600,
    width: 1600,
    height: 900,
    alt: 'A grey living room with a low white sofa and tall windows',
    category: 'Interior',
    title: 'Grey living room',
  },
  duskMeadow: {
    name: 'dusk-meadow-house',
    large: 1200,
    width: 1200,
    height: 800,
    alt: 'A long low house with lit windows behind tall grass at dusk',
    category: 'Exterior',
    title: 'Meadow house',
  },
  bathroom: {
    name: 'bathroom-tub',
    large: 1600,
    width: 1600,
    height: 1067,
    alt: 'A bathroom with a freestanding tub, two basins and oak panelling',
    category: 'Interior',
    title: 'Oak bathroom',
  },
  livingDark: {
    name: 'living-dark',
    large: 1600,
    width: 1600,
    height: 1000,
    alt: 'A dark grey living room with a long sofa and floor-to-ceiling windows',
    category: 'Interior',
    title: 'Dark living room',
  },
  kitchenMarble: {
    name: 'kitchen-marble',
    large: 1600,
    width: 1600,
    height: 1067,
    alt: 'A kitchen with a marble island, bar stools and a pale oak floor',
    category: 'Interior',
    title: 'Marble kitchen',
  },
  nightHouse: {
    name: 'night-house',
    large: 1600,
    width: 1600,
    height: 1067,
    alt: 'A two-storey house on a slope with every window lit at night',
    category: 'Exterior',
    title: 'Hillside house',
  },
  livingBrown: {
    name: 'living-brown-sofa',
    large: 1200,
    width: 1200,
    height: 900,
    alt: 'A living room with a brown leather sofa, a timber ceiling and a glass wall',
    category: 'Interior',
    title: 'Timber living room',
  },
  stoneHouse: {
    name: 'stone-house-night',
    large: 1600,
    width: 1600,
    height: 1067,
    alt: 'A stone house with a lit glass gable and a pool in front at night',
    category: 'Exterior',
    title: 'Stone house',
  },
  kitchenDark: {
    name: 'kitchen-dark',
    large: 1600,
    width: 1600,
    height: 652,
    alt: 'A dark kitchen and dining room with a long table under pendant lamps',
    category: 'Interior',
    title: 'Dark kitchen',
  },
  villaPool: {
    name: 'villa-pool',
    large: 1600,
    width: 1600,
    height: 1067,
    alt: 'A white two-storey villa with a pool and loungers in sunshine',
    category: 'Exterior',
    title: 'Pool villa',
  },
  livingWhite: {
    name: 'living-white',
    large: 1600,
    width: 1600,
    height: 900,
    alt: 'A white living room with a low sofa and a wall of windows',
    category: 'Interior',
    title: 'White living room',
  },
  livingOlive: {
    name: 'living-olive',
    large: 1600,
    width: 1600,
    height: 807,
    alt: 'An open living room with an olive sofa, a dark kitchen and a dining table',
    category: 'Interior',
    title: 'Olive living room',
  },
  facade: {
    name: 'facade-drawing',
    large: 1600,
    width: 1600,
    height: 1218,
    alt: 'Architectural drawings of a row of houses: elevations, sections and a floor plan',
    category: 'Exterior',
    title: 'Facade drawings',
  },
  floorPlan: {
    name: 'floor-plan',
    large: 1600,
    width: 1600,
    height: 1089,
    alt: 'A hand-drawn floor plan of a building on white paper',
    category: 'Interior',
    title: 'Floor plan',
  },
  desk: {
    name: 'desk-monitor',
    large: 1600,
    width: 1600,
    height: 1067,
    alt: 'A desk with a monitor showing an architectural drawing',
    category: 'Interior',
    title: 'Studio desk',
  },
  bedroom: {
    name: 'bedroom-wood',
    large: 1600,
    width: 1600,
    height: 900,
    alt: 'A bedroom with walnut panelling, built-in shelves and warm lamps',
    category: 'Interior',
    title: 'Walnut bedroom',
  },
  poolNight: {
    name: 'pool-night',
    large: 1600,
    width: 1600,
    height: 1067,
    alt: 'A pool lit blue in front of a low building at night',
    category: 'Exterior',
    title: 'Pool at night',
  },
} satisfies Record<string, Shot>;

@Component({
  selector: 'app-landing',
  imports: [RouterLink],
  templateUrl: './landing.html',
  styleUrl: './landing.css',
  host: { '[class.is-animated]': 'animated', '[class.is-light]': "theme() === 'light'" },
})
export class LandingPage {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly document = inject(DOCUMENT);

  protected readonly img = IMG;
  protected readonly shots = SHOTS;
  protected readonly year = new Date().getFullYear();

  /** Motion runs unless the visitor asked the system for less of it. */
  /** The app-wide theme: dark by default, the choice kept for the next visit. */
  protected readonly themes = inject(ThemeService);
  protected readonly theme = this.themes.theme;
  protected readonly appName = APP_NAME;

  protected readonly animated =
    typeof matchMedia === 'function' && !matchMedia('(prefers-reduced-motion: reduce)').matches;

  protected readonly heroWords = [
    'Renders',
    'that',
    'show',
    'the',
    'space',
    'before',
    'it’s',
    'built',
  ];

  protected readonly marquee = [
    'Interiors',
    'Exteriors',
    'Kitchens',
    'Bathrooms',
    'PDF',
    'DWG',
    'SketchUp',
    'Revit',
    'Blender',
    '3ds Max',
    'PNG',
    'TIFF',
    'EXR',
  ];

  protected readonly services = [
    {
      n: '01',
      title: 'Interior renders',
      text: 'Living rooms and bedrooms built from your plan, with the furniture and materials you list.',
      shot: SHOTS.livingGrey,
    },
    {
      n: '02',
      title: 'Exterior renders',
      text: 'The building on its plot in daylight or at dusk, from the street or the garden.',
      shot: SHOTS.duskMeadow,
    },
    {
      n: '03',
      title: 'Kitchens and bathrooms',
      text: 'Close views of worktops, tiles and fittings for joiners and tile suppliers.',
      shot: SHOTS.bathroom,
    },
  ];

  protected readonly gallery: Shot[] = [
    SHOTS.livingDark,
    SHOTS.nightHouse,
    SHOTS.kitchenMarble,
    SHOTS.stoneHouse,
    SHOTS.livingBrown,
    SHOTS.kitchenDark,
    SHOTS.villaPool,
    SHOTS.livingWhite,
  ];
  protected readonly filters: ('All' | Category)[] = ['All', 'Interior', 'Exterior'];
  protected readonly filter = signal<'All' | Category>('All');
  private readonly visibleGallery = computed(() =>
    this.gallery.filter((s) => this.filter() === 'All' || s.category === this.filter()),
  );

  protected readonly pairs: Pair[] = [
    { label: 'Facade', before: SHOTS.facade, after: SHOTS.nightHouse },
    { label: 'Living room', before: SHOTS.floorPlan, after: SHOTS.livingOlive },
  ];
  protected readonly pairIndex = signal(0);
  protected readonly split = signal(50);

  protected readonly steps = [
    {
      n: '01',
      title: 'Send your drawings',
      text: 'Upload plans, sketches or SketchUp, Revit and Blender files up to 500 MB each. Your manager writes a brief for each room.',
      shot: SHOTS.floorPlan,
    },
    {
      n: '02',
      title: 'Fix the hours per room',
      text: 'The visualizer rates each room for views, modelling and lighting. The manager sets its hours before any work starts.',
      shot: SHOTS.desk,
    },
    {
      n: '03',
      title: 'Review each version',
      text: 'You see renders once the manager has checked them. Accept one, or write your changes in the order chat.',
      shot: SHOTS.bedroom,
    },
  ];

  protected readonly statement =
    'No render reaches you before your project manager has checked it against the brief.'.split(
      ' ',
    );

  protected readonly faqs = [
    {
      q: 'Which files can a render order include?',
      a: 'PDF, DWG, SketchUp, Revit, Blender or 3ds Max files, up to 500 MB each.',
    },
    {
      q: 'What are the render prices?',
      a: 'Price on request. We quote once the visualizer has rated each room, so you know the hours before work starts.',
    },
    {
      q: 'How do render changes work?',
      a: 'A fix within the brief is part of the job. A new room or a new layout gets a new brief and new hours first.',
    },
    {
      q: 'Who sees the files in my order?',
      a: 'You, your project manager and the visualizers working on your rooms.',
    },
    {
      q: 'Can I cancel an order?',
      a: 'Yes, at once until a manager takes it. After that, the manager confirms the cancellation.',
    },
  ];
  protected readonly openFaq = signal<number | null>(0);

  protected readonly credits =
    'Arthur Baudry, Lumbardh Plluzhina, John Fornander, Ibrar Tariq, Prydumano Design, Franco Debartolo, Poojan Thanekar, ' +
    'Amsterdam City Archives, Evgeniy Surzhan, Collov Home Design, Lissete Laverde, Igor Savelev, Michael Brown, ' +
    'Fernando Álvarez Rodríguez, Darren Ahmed Arceo';

  private tileReveals?: ScrollTrigger[];
  /** Tile sizes for the full gallery, used on the first render. */
  protected readonly initialSizes = tileSizes(this.gallery.length);

  protected readonly scrolled = signal(false);
  protected readonly pastHero = signal(false);
  protected readonly menuOpen = signal(false);
  protected readonly lightbox = signal<number | null>(null);
  protected readonly lightboxShot = computed(() => {
    const i = this.lightbox();
    return i === null ? null : this.visibleGallery()[i];
  });

  constructor() {
    const destroyRef = inject(DestroyRef);
    let ctx: gsap.Context | undefined;
    let mm: gsap.MatchMedia | undefined;

    const onScroll = () => {
      this.scrolled.set(scrollY > 40);
      // the phone dock shows between the hero and the closing block, which carry the same button themselves
      const cta = this.host.nativeElement.querySelector('.cta');
      const ctaInView = !!cta && cta.getBoundingClientRect().top < innerHeight;
      this.pastHero.set(scrollY > innerHeight * 0.85 && !ctaInView);
    };

    afterNextRender(() => {
      addEventListener('scroll', onScroll, { passive: true });
      onScroll();
      if (this.animated) {
        ctx = gsap.context(() => this.animate(), this.host.nativeElement);
        mm = this.responsiveMotion();
      }
    });

    destroyRef.onDestroy(() => {
      removeEventListener('scroll', onScroll);
      mm?.revert();
      ctx?.revert();
      this.document.body.style.overflow = '';
    });
  }

  protected src(shot: Shot): string {
    return `${IMG}/${shot.name}-800.webp`;
  }

  protected srcset(shot: Shot): string {
    return `${IMG}/${shot.name}-800.webp 800w, ${IMG}/${shot.name}-${shot.large}.webp ${shot.large}w`;
  }

  protected toggleMenu(open = !this.menuOpen()): void {
    this.menuOpen.set(open);
    this.document.body.style.overflow = open ? 'hidden' : '';
  }

  protected scrollTo(id: string, event?: Event): void {
    event?.preventDefault();
    this.toggleMenu(false);
    this.document
      .getElementById(id)
      ?.scrollIntoView({ behavior: this.animated ? 'smooth' : 'auto' });
  }

  /**
   * Filters the gallery with a short fade. The tiles never leave their grid cells, so they cannot
   * slide over each other; a click during the fade simply takes over from it.
   */
  protected setFilter(value: 'All' | Category): void {
    if (value === this.filter()) return;
    const root = this.host.nativeElement;
    const grid = root.querySelector<HTMLElement>('.work__grid');
    const tiles = [...root.querySelectorAll<HTMLElement>('.work__tile')];
    if (!grid) return;

    // the scroll entrance gives way to the filter: one animation owns a tile at a time
    this.tileReveals?.forEach((trigger) => trigger.kill());
    this.tileReveals = undefined;
    gsap.killTweensOf([grid, ...tiles, ...tiles.map((tile) => tile.querySelector('img'))]);
    gsap.set(tiles, { clearProps: 'clipPath,opacity,transform' });
    this.filter.set(value);

    const show = () => {
      tiles.forEach((tile) => {
        tile.hidden = value !== 'All' && tile.dataset['category'] !== value;
      });
      const visible = tiles.filter((tile) => !tile.hidden);
      const sizes = tileSizes(visible.length);
      visible.forEach((tile, i) => (tile.dataset['size'] = sizes[i]));
      ScrollTrigger.refresh();
    };

    if (!this.animated) {
      show();
      return;
    }
    gsap.to(grid, {
      opacity: 0,
      duration: 0.18,
      ease: 'power1.out',
      onComplete: () => {
        show();
        gsap.to(grid, { opacity: 1, duration: 0.4, ease: 'power2.out', clearProps: 'opacity' });
      },
    });
  }

  protected openLightbox(shot: Shot): void {
    this.lightbox.set(this.visibleGallery().indexOf(shot));
    this.document.body.style.overflow = 'hidden';
    // the dialog takes the focus once it is drawn, so the arrow keys and Escape work at once
    setTimeout(() => this.host.nativeElement.querySelector<HTMLElement>('.lightbox')?.focus(), 50);
  }

  protected closeLightbox(): void {
    this.lightbox.set(null);
    this.document.body.style.overflow = '';
  }

  protected stepLightbox(delta: number): void {
    const count = this.visibleGallery().length;
    this.lightbox.update((i) => (i === null ? null : (i + delta + count) % count));
  }

  protected onLightboxKey(event: KeyboardEvent): void {
    if (event.key === 'Escape') this.closeLightbox();
    if (event.key === 'ArrowRight') this.stepLightbox(1);
    if (event.key === 'ArrowLeft') this.stepLightbox(-1);
  }

  protected choosePair(index: number): void {
    this.pairIndex.set(index);
    this.split.set(50);
  }

  protected onSplit(event: Event): void {
    this.split.set(Number((event.target as HTMLInputElement).value));
  }

  protected toggleFaq(index: number): void {
    this.openFaq.update((open) => (open === index ? null : index));
  }

  /** Motion for every screen size: the hero, reveals, counters, the statement and the slider's intro. */
  private animate(): void {
    const root = this.host.nativeElement;

    // the hero: the photograph settles, the headline rises word by word, then the lead and the buttons
    const intro = gsap.timeline({ defaults: { ease: 'power4.out' } });
    intro
      .fromTo(
        '.hero__media img',
        { scale: 1.25 },
        { scale: 1.08, duration: 2.4, ease: 'power2.out' },
        0,
      )
      .fromTo(
        '.hero__word > span',
        { y: 0, yPercent: 110 },
        { yPercent: 0, duration: 1.1, stagger: 0.07 },
        0.2,
      )
      .from('.hero [data-hero-fade]', { y: 30, opacity: 0, duration: 0.9, stagger: 0.1 }, 0.7)
      .from('.nav', { y: -30, opacity: 0, duration: 0.8, clearProps: 'transform,opacity' }, 0.4); // a transform left on the bar would trap the fixed menu inside it

    // the hero drifts and dims as it leaves
    gsap.to('.hero__media img', {
      yPercent: 18,
      ease: 'none',
      scrollTrigger: { trigger: '.hero', start: 'top top', end: 'bottom top', scrub: true },
    });
    gsap.to('.hero__content', {
      yPercent: -30,
      opacity: 0,
      ease: 'none',
      scrollTrigger: { trigger: '.hero', start: 'top top', end: 'bottom 30%', scrub: true },
    });

    // headings and text blocks rise into place once
    gsap.utils.toArray<HTMLElement>('[data-reveal]').forEach((el) => {
      gsap.from(el, {
        y: 60,
        opacity: 0,
        duration: 1.1,
        ease: 'power3.out',
        scrollTrigger: { trigger: el, start: 'top 88%', once: true },
      });
    });

    // photographs open from the bottom edge and settle
    gsap.utils.toArray<HTMLElement>('[data-clip]').forEach((el) => {
      const img = el.querySelector('img');
      const tl = gsap.timeline({ scrollTrigger: { trigger: el, start: 'top 85%', once: true } });
      tl.fromTo(
        el,
        { clipPath: 'inset(100% 0% 0% 0%)' },
        { clipPath: 'inset(0% 0% 0% 0%)', duration: 1.3, ease: 'power4.inOut' },
      );
      if (img) tl.fromTo(img, { scale: 1.3 }, { scale: 1, duration: 1.6, ease: 'power3.out' }, 0);
    });

    // the gallery tiles come in one after another
    // Each tile opens inside its own frame (a clip from the bottom edge, the photo settling from a
    // slight zoom), so a tile never moves out of its grid cell and over its neighbours.
    this.tileReveals = ScrollTrigger.batch('.work__tile', {
      start: 'top 90%',
      once: true,
      onEnter: (batch) => {
        gsap.fromTo(
          batch,
          { clipPath: 'inset(100% 0% 0% 0%)' },
          {
            clipPath: 'inset(0% 0% 0% 0%)',
            duration: 1.1,
            stagger: 0.12,
            ease: 'power4.inOut',
            clearProps: 'clipPath',
          },
        );
        gsap.fromTo(
          batch.map((tile) => tile.querySelector('img')),
          { scale: 1.15 },
          { scale: 1, duration: 1.5, stagger: 0.12, ease: 'power3.out', clearProps: 'transform' },
        );
      },
    });

    // the statement lights up word by word as it is read
    gsap.fromTo(
      '.statement__word',
      { opacity: 0.12 },
      {
        opacity: 1,
        stagger: 0.1,
        ease: 'none',
        scrollTrigger: { trigger: '.statement', start: 'top 75%', end: 'bottom 55%', scrub: true },
      },
    );

    // the slider sweeps once to show it can be dragged
    const sweep = { value: 50 };
    gsap
      .timeline({ scrollTrigger: { trigger: '.compare', start: 'top 70%', once: true } })
      .to(sweep, {
        value: 12,
        duration: 0.9,
        ease: 'power2.inOut',
        onUpdate: () => this.split.set(sweep.value),
      })
      .to(sweep, {
        value: 88,
        duration: 1.2,
        ease: 'power2.inOut',
        onUpdate: () => this.split.set(sweep.value),
      })
      .to(sweep, {
        value: 50,
        duration: 0.8,
        ease: 'power2.inOut',
        onUpdate: () => this.split.set(sweep.value),
      });

    // the closing photograph drifts behind its words
    gsap.fromTo(
      '.cta__media img',
      { yPercent: -12, scale: 1.15 },
      {
        yPercent: 12,
        ease: 'none',
        scrollTrigger: { trigger: '.cta', start: 'top bottom', end: 'bottom top', scrub: true },
      },
    );

    this.magnetic(root);
    this.galleryCursor(root);
  }

  /** Motion that depends on the screen: the process scrolls sideways on a wide screen and stacks on a narrow one. */
  private responsiveMotion(): gsap.MatchMedia {
    const mm = gsap.matchMedia(this.host.nativeElement);

    mm.add('(min-width: 1024px)', () => {
      const track = this.host.nativeElement.querySelector<HTMLElement>('.process__track');
      if (!track) return;
      const distance = () => track.scrollWidth - innerWidth;
      const slide = gsap.to(track, {
        x: () => -distance(),
        ease: 'none',
        scrollTrigger: {
          trigger: '.process',
          start: 'top top',
          end: () => `+=${distance()}`,
          pin: true,
          scrub: 1,
          invalidateOnRefresh: true,
        },
      });
      gsap.to('.process__bar span', {
        scaleX: 1,
        ease: 'none',
        scrollTrigger: {
          trigger: '.process',
          start: 'top top',
          end: () => `+=${distance()}`,
          scrub: true,
        },
      });
      // each step's photograph pans slightly against the slide
      gsap.utils.toArray<HTMLElement>('.step__media img').forEach((img) => {
        gsap.fromTo(
          img,
          { xPercent: -8 },
          {
            xPercent: 8,
            ease: 'none',
            scrollTrigger: {
              trigger: img,
              containerAnimation: slide,
              start: 'left right',
              end: 'right left',
              scrub: true,
            },
          },
        );
      });
    });

    mm.add('(max-width: 1023px)', () => {
      gsap.utils.toArray<HTMLElement>('.step').forEach((step) => {
        gsap.from(step, {
          y: 70,
          opacity: 0,
          duration: 1,
          ease: 'power3.out',
          scrollTrigger: { trigger: step, start: 'top 85%', once: true },
        });
      });
    });

    return mm;
  }

  /** Buttons marked data-magnetic lean toward a mouse pointer. */
  private magnetic(root: HTMLElement): void {
    if (!matchMedia('(hover: hover) and (pointer: fine)').matches) return;
    root.querySelectorAll<HTMLElement>('[data-magnetic]').forEach((el) => {
      const x = gsap.quickTo(el, 'x', { duration: 0.5, ease: 'power3.out' });
      const y = gsap.quickTo(el, 'y', { duration: 0.5, ease: 'power3.out' });
      el.addEventListener('pointermove', (e) => {
        const r = el.getBoundingClientRect();
        x((e.clientX - r.left - r.width / 2) * 0.3);
        y((e.clientY - r.top - r.height / 2) * 0.4);
      });
      el.addEventListener('pointerleave', () => {
        x(0);
        y(0);
      });
    });
  }

  /** A round "View" label follows a mouse pointer over the gallery. */
  private galleryCursor(root: HTMLElement): void {
    if (!matchMedia('(hover: hover) and (pointer: fine)').matches) return;
    const cursor = root.querySelector<HTMLElement>('.work__cursor');
    const grid = root.querySelector<HTMLElement>('.work__grid');
    if (!cursor || !grid) return;
    const x = gsap.quickTo(cursor, 'x', { duration: 0.35, ease: 'power3.out' });
    const y = gsap.quickTo(cursor, 'y', { duration: 0.35, ease: 'power3.out' });
    grid.addEventListener('pointermove', (e) => {
      x(e.clientX);
      y(e.clientY);
    });
    grid.addEventListener('pointerenter', () =>
      gsap.to(cursor, { scale: 1, opacity: 1, duration: 0.3 }),
    );
    grid.addEventListener('pointerleave', () =>
      gsap.to(cursor, { scale: 0, opacity: 0, duration: 0.3 }),
    );
  }
}

