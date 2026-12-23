import { ReconciliationException } from './reconciliation-exception';

export interface CheckLoanResponse {
  created: boolean;
  reconciliationException: ReconciliationException;
}
