export interface ReconciliationException {
    id: number;
    loanId: number;
    calculatedBalanceCents: number;
    reportedBalanceCents: number;
    differenceCents: number;
    status: 'Open' | 'Resolved';
    createdAtUtc: string;
    resolvedAtUtc: string | null;
    resolutionNote: string | null;
    reopenedAtUtc : string | null;
    reopenedNote : string | null;
}