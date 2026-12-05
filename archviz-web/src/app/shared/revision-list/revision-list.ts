import { DatePipe } from '@angular/common';
import { booleanAttribute, Component, input, output } from '@angular/core';
import { Revision } from '../../core/models';

/**
 * Change requests of a scene, newest last. Open ones are marked on the left edge. The manager also
 * sees a Classify button on client requests that have not been classified yet.
 */
@Component({
  selector: 'app-revision-list',
  imports: [DatePipe],
  templateUrl: './revision-list.html',
  styleUrl: './revision-list.css',
})
export class RevisionList {
  readonly revisions = input.required<Revision[]>();
  /** Shows the Classify button on unclassified client requests. */
  readonly canClassify = input(false, { transform: booleanAttribute });
  readonly classify = output<Revision>();

  protected isWaitingForClassification(revision: Revision): boolean {
    return !revision.isInternal && !revision.classification;
  }
}
