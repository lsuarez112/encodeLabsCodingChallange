export type Categoria = "adulto" | "juvenil" | "niño";

export const CATEGORIAS: { value: Categoria; label: string }[] = [
    { value: "adulto", label: "Adulto" },
    { value: "juvenil", label: "Juvenil" },
    { value: "niño", label: "Niño" },
];

// 0 = activa, 1 = revocada, 2 = suspendida (consigna 4.1.2)
export type CredentialStatus = 0 | 1 | 2;

export interface CredentialSubject {
    apellido: string;
    categoria: Categoria;
    dni: string;
    foto: string;
    id: string;
    nombre: string;
    numeroSocio: string;
}

export interface Proof {
    type: string;
    created: string;
    verificationMethod: string;
    proofValue: string;
}

export interface VerifiableCredential {
    credentialStatus: CredentialStatus;
    credentialSubject: CredentialSubject;
    id: string;
    issuer: string;
    type: string[];
    validFrom: string;   // ISO 8601 UTC, ej. "2026-08-09T14:32:10Z"
    validUntil: string;
    proof: Proof;
}

export interface AltaSocioRequest {
    nombre: string;
    apellido: string;
    dni: string;        // solo dígitos: quitar puntos antes de enviar
    categoria: Categoria;
    foto: string;
}

// Formato de error del backend (RFC 9457). En los 400, `errors` trae un
// arreglo de mensajes por campo, con claves en PascalCase ("Nombre", "Dni"...).
export interface ProblemDetails {
    title?: string;
    status?: number;
    detail?: string;
    errors?: Record<string, string[]>;
}