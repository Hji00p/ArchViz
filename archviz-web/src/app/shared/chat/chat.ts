import { DatePipe } from '@angular/common';
import {
  afterNextRender,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { errorMessage } from '../../core/errors';
import { ChatMessage } from '../../core/models';
import { Icon } from '../ui/icon';

const STORAGE_KEY = 'planlight.chat.collapsed';

/**
 * Order chat (client and manager) or scene chat (manager and visualizer), depending on sceneId.
 * The API returns the newest 50 messages first; older ones load with "Show older".
 * The header folds the chat away; a folded chat shows its last message, and stays folded on the next visit.
 */
@Component({
  selector: 'app-chat',
  imports: [DatePipe, FormsModule, Icon],
  templateUrl: './chat.html',
  styleUrl: './chat.css',
})
export class Chat {
  private static nextId = 0;

  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly injector = inject(Injector);

  readonly orderId = input.required<number>();
  readonly sceneId = input<number>();
  readonly title = input('Chat');
  readonly readOnly = input(false);

  protected readonly bodyId = `chat-body-${Chat.nextId++}`;
  protected readonly messages = signal<ChatMessage[]>([]);
  protected readonly hasMore = signal(false);
  protected readonly error = signal('');
  protected readonly sending = signal(false);
  protected readonly loading = signal(false);
  protected readonly collapsed = signal(false);
  protected readonly myId = () => this.auth.user()?.userId;
  protected draft = '';

  protected readonly last = computed(() => this.messages().at(-1));
  protected readonly countLabel = computed(() => {
    const count = this.messages().length;
    if (count === 0) return 'No messages yet';
    return `${count}${this.hasMore() ? '+' : ''} message${count === 1 ? '' : 's'}`;
  });

  private readonly list = viewChild<ElementRef<HTMLElement>>('list');
  private readonly key = computed(() => `${this.orderId()}:${this.sceneId() ?? ''}`);

  constructor() {
    effect(() => {
      this.orderId();
      this.sceneId();
      void this.load();
    });
    effect(() => this.collapsed.set(readCollapsed().includes(this.key())));
  }

  protected toggle(): void {
    const collapsed = !this.collapsed();
    this.collapsed.set(collapsed);
    const keys = readCollapsed().filter((k) => k !== this.key());
    if (collapsed) keys.push(this.key());
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(keys.slice(-100)));
    } catch {
      // Private mode or a full storage: the chat simply opens again next time.
    }
    if (!collapsed) this.scrollToEnd();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      const page = await this.api.messages(this.orderId(), this.sceneId());
      this.messages.set([...page].reverse());
      this.hasMore.set(page.length === 50);
      this.error.set('');
      this.scrollToEnd();
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.loading.set(false);
    }
  }

  async loadOlder(): Promise<void> {
    const oldest = this.messages()[0];
    if (!oldest) return;
    const page = await this.api.messages(this.orderId(), this.sceneId(), oldest.id);
    this.messages.update((current) => [...[...page].reverse(), ...current]);
    this.hasMore.set(page.length === 50);
  }

  async send(): Promise<void> {
    const content = this.draft.trim();
    if (!content) return;
    this.sending.set(true);
    try {
      await this.api.sendMessage(this.orderId(), content, this.sceneId());
      this.draft = '';
      await this.load();
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.sending.set(false);
    }
  }

  /** Shows the newest message once the list has rendered. */
  private scrollToEnd(): void {
    afterNextRender(
      () => {
        const list = this.list()?.nativeElement;
        list?.scrollTo({ top: list.scrollHeight, behavior: 'instant' });
      },
      { injector: this.injector },
    );
  }
}

function readCollapsed(): string[] {
  try {
    const value = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '[]');
    return Array.isArray(value) ? value : [];
  } catch {
    return [];
  }
}
