import type { CredentialStatus } from "@/api/types";

const fecha = new Intl.DateTimeFormat("es-AR", { dateStyle: "medium" });
export const formatFecha = (iso: string) => fecha.format(new Date(iso));

export const ESTADOS: Record<CredentialStatus, { label: string; variant: "default" | "destructive" | "secondary" }> = {
    0: { label: "Activa", variant: "default" },
    1: { label: "Revocada", variant: "destructive" },
    2: { label: "Suspendida", variant: "secondary" },
};