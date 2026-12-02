import type { VerifiableCredential } from "@/api/types";
import { formatFecha } from "@/lib/format";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";

interface Props {
    credencial: VerifiableCredential;
    onVolver: () => void;
}

export function ResultadoAlta({ credencial, onVolver }: Props) {
    const s = credencial.credentialSubject;
    return (
        <Card className="mx-auto max-w-md text-center">
            <CardHeader>
                <CardTitle>Credencial emitida</CardTitle>
                <CardDescription>{s.nombre} {s.apellido}</CardDescription>
            </CardHeader>
            <CardContent className="grid gap-6">
                <div>
                    <p className="text-sm text-muted-foreground">Número de socio</p>
                    <p className="font-mono text-5xl font-bold tracking-wider">{s.numeroSocio}</p>
                </div>
                <div>
                    <p className="text-sm text-muted-foreground">Vigencia</p>
                    <p>{formatFecha(credencial.validFrom)} – {formatFecha(credencial.validUntil)}</p>
                </div>
                <Button onClick={onVolver}>Volver al listado</Button>
            </CardContent>
        </Card>
    );
}