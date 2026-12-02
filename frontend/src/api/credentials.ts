import type { AltaSocioRequest, ProblemDetails, VerifiableCredential } from "./types";

const BASE = `${import.meta.env.VITE_API_URL}/api/credentials`;

export class ApiError extends Error {
    readonly status: number;
    readonly fieldErrors: Record<string, string>;

    constructor(message: string, status: number, fieldErrors: Record<string, string> = {}) {
        super(message);
        this.name = "ApiError";
        this.status = status;
        this.fieldErrors = fieldErrors;
    }
}

async function toApiError(res: Response): Promise<ApiError> {
    const problem: ProblemDetails = await res.json().catch(() => ({}));

    if (res.status === 400 && problem.errors) {
        // "Nombre" → "nombre", para que coincida con los campos del formulario
        const fieldErrors = Object.fromEntries(
            Object.entries(problem.errors).map(([k, v]) => [k.charAt(0).toLowerCase() + k.slice(1), v[0]]),
        );
        return new ApiError("Revisá los datos marcados.", 400, fieldErrors);
    }
    if (res.status === 409) {
        return new ApiError(problem.detail ?? "Ya existe una credencial para ese DNI.", 409);
    }
    return new ApiError("No se pudo completar la operación. Intentá de nuevo más tarde.", res.status);
}

export async function listarCredenciales(): Promise<VerifiableCredential[]> {
    const res = await fetch(BASE);
    if (!res.ok) throw await toApiError(res);
    return res.json();
}

export async function crearCredencial(req: AltaSocioRequest): Promise<VerifiableCredential> {
    const res = await fetch(BASE, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ ...req, dni: req.dni.replace(/\D/g, "") }),
    });
    if (!res.ok) throw await toApiError(res);
    return res.json();
}