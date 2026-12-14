"use client";
import { use } from "react";
import { useQuery } from "@tanstack/react-query";
import { usePublisher } from "@/components/console-shell";
import { AppForm } from "@/components/app-form";
import { Failure, Loading } from "@/components/feedback";
import { api, publisherPath, type StoreApp } from "@/lib/api";
export default function EditPage({
  params,
}: {
  params: Promise<{ id: string }>;
}) {
  const { id } = use(params);
  const publisher = usePublisher();
  const app = useQuery({
    queryKey: ["app", publisher.id, id],
    queryFn: () =>
      api<StoreApp>(
        `${publisherPath(publisher.id)}/apps/${encodeURIComponent(id)}`,
      ),
  });
  if (app.isPending) return <Loading />;
  if (app.error)
    return <Failure error={app.error} retry={() => void app.refetch()} />;
  return <AppForm key={`${app.data.id}-${app.data.version}`} app={app.data} />;
}
