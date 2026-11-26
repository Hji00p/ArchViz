import { DatePipe } from '@angular/common';
import { Component, effect, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { errorMessage } from '../core/errors';
import { ChatMessage } from '../core/models';

/**
 * Order chat (client and manager) or scene chat (manager and visualizer), depending on sceneId.
 * The API returns the newest 50 messages first; older ones load with "Show older".
 */
@Component({
  selector: 'app-chat',
  imports: [FormsModule, DatePipe],
  template: `
    <div class="card stack">
      <div class="row">
        <h2>{{ title() }}</h2>
        <span class="spacer"></span>
        <button class="secondary" (click)="load()">Refresh</button>
      </div>

      @if (error()) { <div class="alert error">{{ error() }}</div> }

      @if (hasMore()) {
        <button class="link" (click)="loadOlder()">Show older messages</button>
      }

      <ul class="messages">
        @for (message of messages(); track message.id) {
          <li [class.mine]="message.senderId === myId()">
            <div class="bubble pre">{{ message.content }}</div>
            <span class="muted small">{{ message.sentAt | date: 'short' }}</span>
          </li>
        } @empty {
          <li class="empty">No messages yet.</li>
        }
      </ul>

      @if (!readOnly()) {
        <form class="row" (ngSubmit)="send()">
          <input name="content" [(ngModel)]="draft" placeholder="Write a message…" maxlength="4000" aria-label="Message" />
          <button type="submit" [disabled]="!draft.trim() || sending()">Send</button>
        </form>
      }
    </div>
  `,
  styles: `
    .messages { list-style: none; margin: 0; padding: 0; display: grid; gap: .6rem; max-height: 360px; overflow: auto; }
    .messages li { display: grid; justify-items: start; gap: .15rem; }
    .messages li.mine { justify-items: end; }
    .bubble { background: var(--surface-muted); border-radius: 10px; padding: .45rem .7rem; max-width: 80%; }
    .mine .bubble { background: var(--accent-soft); }
    form input { flex: 1; }
  `,
})
export class Chat {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);

  readonly orderId = input.required<number>();
  readonly sceneId = input<number>();
  readonly title = input('Chat');
  readonly readOnly = input(false);

  protected readonly messages = signal<ChatMessage[]>([]);
  protected readonly hasMore = signal(false);
  protected readonly error = signal('');
  protected readonly sending = signal(false);
  protected readonly myId = () => this.auth.user()?.userId;
  protected draft = '';

  constructor() {
    effect(() => {
      this.orderId();
      this.sceneId();
      void this.load();
    });
  }

  async load(): Promise<void> {
    try {
      const page = await this.api.messages(this.orderId(), this.sceneId());
      this.messages.set([...page].reverse());
      this.hasMore.set(page.length === 50);
      this.error.set('');
    } catch (error) {
      this.error.set(errorMessage(error));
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
}
