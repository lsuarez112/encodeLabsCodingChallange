import { useEffect, useState } from "react";
import { ApiError, listarCredenciales } from "@/api/credentials";
import { CATEGORIAS, type VerifiableCredential } from "@/api/types";
import { ESTADOS, formatFecha } from "@/lib/format";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";

type Estado =
    | { tipo: "cargando" }
    | { tipo: "error"; mensaje: string }
    | { tipo: "listo"; credenciales: VerifiableCredential[] };

const etiquetaCategoria = (valor: string) => CATEGORIAS.find((c) => c.value === valor)?.label ?? valor;

export function ListadoCredenciales({ onNueva }: { onNueva: () => void }) {
    const [estado, setEstado] = useState<Estado>({ tipo: "cargando" });

    useEffect(() => {
        let cancelado = false; // evita actualizar el estado si el componente ya se desmontó
        listarCredenciales()
            .then((credenciales) => !cancelado && setEstado({ tipo: "listo", credenciales }))
            .catch((e: unknown) =>
                !cancelado &&
                setEstado({
                    tipo: "error",
                    mensaje: e instanceof ApiError ? e.message : "No se pudo conectar con el servidor.",
                }),
            );
        return () => { cancelado = true; };
    }, []);

    return (
        <section className="grid gap-4">
            <div className="flex items-center justify-between">
                <h2 className="text-lg font-medium">Credenciales emitidas</h2>
                <Button onClick={onNueva}>Nueva credencial</Button>
            </div>

            {estado.tipo === "cargando" && (
                <div className="grid gap-2">
                    {[0, 1, 2].map((i) => <Skeleton key={i} className="h-12 w-full" />)}
                </div>
            )}

            {estado.tipo === "error" && (
                <Alert variant="destructive">
                    <AlertTitle>No se pudo cargar el listado</AlertTitle>
                    <AlertDescription>{estado.mensaje}</AlertDescription>
                </Alert>
            )}

            {/* UC02, extensión 2a: estado vacío */}
            {estado.tipo === "listo" && estado.credenciales.length === 0 && (
                <div className="grid place-items-center gap-3 rounded-lg border border-dashed p-10 text-center">
                    <p className="text-muted-foreground">Todavía no hay credenciales emitidas.</p>
                    <Button variant="outline" onClick={onNueva}>Emitir la primera</Button>
                </div>
            )}

            {estado.tipo === "listo" && estado.credenciales.length > 0 && (
                <div className="overflow-x-auto rounded-lg border">
                    <Table>
                        <TableHeader>
                            <TableRow>
                                <TableHead>Foto</TableHead>
                                <TableHead>Nombre</TableHead>
                                <TableHead>Apellido</TableHead>
                                <TableHead>Categoría</TableHead>
                                <TableHead>N.º de socio</TableHead>
                                <TableHead>Vigencia</TableHead>
                                <TableHead>Estado</TableHead>
                            </TableRow>
                        </TableHeader>
                        <TableBody>
                            {estado.credenciales.map((c) => {
                                const s = c.credentialSubject;
                                const est = ESTADOS[c.credentialStatus];
                                return (
                                    <TableRow key={c.id}>
                                        <TableCell>
                                            <img src={s.foto} alt={`${s.nombre} ${s.apellido}`}
                                                className="size-10 rounded-full object-cover bg-muted" />
                                        </TableCell>
                                        <TableCell>{s.nombre}</TableCell>
                                        <TableCell>{s.apellido}</TableCell>
                                        <TableCell>{etiquetaCategoria(s.categoria)}</TableCell>
                                        <TableCell className="font-mono">{s.numeroSocio}</TableCell>
                                        <TableCell className="whitespace-nowrap">
                                            {formatFecha(c.validFrom)} – {formatFecha(c.validUntil)}
                                        </TableCell>
                                        <TableCell><Badge variant={est.variant}>{est.label}</Badge></TableCell>
                                    </TableRow>
                                );
                            })}
                        </TableBody>
                    </Table>
                </div>
            )}
        </section>
    );
}