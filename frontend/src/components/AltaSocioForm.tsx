import { useState, type FormEvent, type ReactNode } from "react";
import { ApiError, crearCredencial } from "@/api/credentials";
import { CATEGORIAS, type Categoria, type VerifiableCredential } from "@/api/types";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";

type Form = { nombre: string; apellido: string; dni: string; categoria: Categoria | ""; foto: string };
const VACIO: Form = { nombre: "", apellido: "", dni: "", categoria: "", foto: "" };

interface Props {
    onCreada: (credencial: VerifiableCredential) => void;
    onCancelar: () => void;
}

export function AltaSocioForm({ onCreada, onCancelar }: Props) {
    const [form, setForm] = useState<Form>(VACIO);
    const [errores, setErrores] = useState<Record<string, string>>({});
    const [errorGeneral, setErrorGeneral] = useState<string | null>(null);
    const [enviando, setEnviando] = useState(false);

    const set = <K extends keyof Form>(campo: K, valor: Form[K]) =>
        setForm((f) => ({ ...f, [campo]: valor }));

    async function onSubmit(e: FormEvent<HTMLFormElement>) {
        e.preventDefault();
        setEnviando(true);
        setErrores({});
        setErrorGeneral(null);
        try {
            // La validación de verdad la hace el backend: una sola fuente de reglas.
            onCreada(await crearCredencial({ ...form, categoria: form.categoria as Categoria }));
        } catch (err) {
            if (err instanceof ApiError) {
                setErrores(err.fieldErrors);
                setErrorGeneral(err.message);
            } else {
                setErrorGeneral("No se pudo conectar con el servidor.");
            }
        } finally {
            setEnviando(false);
        }
    }

    return (
        <Card className="mx-auto max-w-lg">
            <CardHeader><CardTitle>Nueva credencial de socio</CardTitle></CardHeader>
            <CardContent>
                <form onSubmit={onSubmit} className="grid gap-4" noValidate>
                    {errorGeneral && (
                        <Alert variant="destructive"><AlertDescription>{errorGeneral}</AlertDescription></Alert>
                    )}

                    <Campo id="nombre" label="Nombre" error={errores.nombre}>
                        <Input id="nombre" value={form.nombre} aria-invalid={!!errores.nombre}
                            onChange={(e) => set("nombre", e.target.value)} />
                    </Campo>

                    <Campo id="apellido" label="Apellido" error={errores.apellido}>
                        <Input id="apellido" value={form.apellido} aria-invalid={!!errores.apellido}
                            onChange={(e) => set("apellido", e.target.value)} />
                    </Campo>

                    <Campo id="dni" label="DNI" error={errores.dni}>
                        <Input id="dni" inputMode="numeric" placeholder="30.123.456" value={form.dni}
                            aria-invalid={!!errores.dni} onChange={(e) => set("dni", e.target.value)} />
                    </Campo>

                    <Campo id="categoria" label="Categoría" error={errores.categoria}>
                        <Select items={CATEGORIAS} value={form.categoria || null}
                            onValueChange={(v) => set("categoria", (v ?? "") as Categoria | "")}>
                            <SelectTrigger id="categoria" className="w-full" aria-invalid={!!errores.categoria}>
                                <SelectValue placeholder="Elegí una categoría" />
                            </SelectTrigger>
                            <SelectContent>
                                {CATEGORIAS.map((c) => <SelectItem key={c.value} value={c.value}>{c.label}</SelectItem>)}
                            </SelectContent>
                        </Select>
                    </Campo>

                    <Campo id="foto" label="Foto (URL)" error={errores.foto}>
                        <Input id="foto" type="url" placeholder="https://..." value={form.foto}
                            aria-invalid={!!errores.foto} onChange={(e) => set("foto", e.target.value)} />
                    </Campo>

                    <div className="flex justify-end gap-2">
                        <Button type="button" variant="ghost" onClick={onCancelar} disabled={enviando}>Cancelar</Button>
                        <Button type="submit" disabled={enviando}>{enviando ? "Emitiendo…" : "Emitir credencial"}</Button>
                    </div>
                </form>
            </CardContent>
        </Card>
    );
}

function Campo({ id, label, error, children }: { id: string; label: string; error?: string; children: ReactNode }) {
    return (
        <div className="grid gap-1.5">
            <Label htmlFor={id}>{label}</Label>
            {children}
            {error && <p className="text-sm text-destructive">{error}</p>}
        </div>
    );
}