import { DatePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../../core/api.service';
import { errorMessage } from '../../../core/errors';
import { AuditEntry, Paged } from '../../../core/models';
import { Pager } from '../../../shared/ui/pager';

/** Audit log of changes to business data. */
@Component({
  selector: 'app-admin-audit',
  imports: [DatePipe, FormsModule, Pager],
  templateUrl: './admin-audit.html',
  styleUrl: './admin-audit.css',
})
export class AdminAuditPage implements OnInit {
  private readonly api = inject(ApiService);

  protected readonly entries = signal<Paged<AuditEntry> | null>(null);
  protected readonly page = signal(1);
  protected readonly error = signal('');
  protected entityType = '';
  protected entityId = '';

  ngOnInit(): void {
    void this.load(1);
  }

  async load(page: number): Promise<void> {
    try {
      this.entries.set(await this.api.auditLog(this.entityType.trim(), this.entityId.trim(), page));
      this.page.set(page);
    } catch (error) {
      this.error.set(errorMessage(error));
    }
  }
}
