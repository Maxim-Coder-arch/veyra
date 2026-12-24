import { keepPreviousData, useQuery, } from "@tanstack/react-query";

import { ChevronLeft, ChevronRight, Film, } from "lucide-react-native";

import { useEffect, useState } from "react";

import { Pressable, ScrollView, Text, TextInput, View, } from "react-native";

import { categoriesOptions } from "@/entities/category";

import { studioVideosOptions, type StudioVideo, type VideoOrder, } from "@/entities/video/studio";

import { DeleteVideoDialog } from "@/features/studio-video/delete-video-dialog";

import { colors, sizes } from "@/shared/config/theme";

import { useCurrentUser } from "@/shared/model/auth";

import { SelectMenu } from "@/shared/ui/select-menu";

import { WorkspaceError, WorkspaceLoading, workspace, } from "@/shared/ui/workspace";

import { StudioVideoTable } from "@/widgets/studio-video-table";

import { styles } from "../styles/studio.styles";

const PAGE_SIZE = 12;

const sortOptions = [
  { value: "date_desc", label: "Сначала новые" },
  { value: "date_asc", label: "Сначала старые" },
] as const;

export function StudioContent() {
  const userId = useCurrentUser().data?.id ?? "";
  const [sort, setSort] = useState<VideoOrder>("date_desc");
  const [categoryId, setCategoryId] = useState("");
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const [selected, setSelected] = useState<StudioVideo | null>(null);
  const [notice, setNotice] = useState("");
  const categories = useQuery(categoriesOptions);
  const query = useQuery({
    ...studioVideosOptions(userId, {
      page,
      pageSize: PAGE_SIZE,
      sort,
      categoryId: categoryId || undefined,
    }),
    placeholderData: keepPreviousData,
  });
  const result = query.data;
  const totalPages = Math.max(1, result?.totalPages ?? 1);
  const needsCorrection = Boolean(
    result && !query.isPlaceholderData && page > totalPages,
  );
  const keyword = search.trim().toLocaleLowerCase("ru");
  const visible =
    result?.items.filter((video) =>
      video.title.toLocaleLowerCase("ru").includes(keyword),
    ) ?? [];
  const isUpdating = query.isPlaceholderData || needsCorrection;

  useEffect(() => {
    if (needsCorrection) setPage(totalPages);
  }, [needsCorrection, totalPages]);

  const categoryOptions = [
    { value: "", label: "Все категории" },
    ...(categories.data ?? []).map(({ id, name }) => ({
      value: id,
      label: name,
    })),
  ];

  return (
    <ScrollView
      contentContainerStyle={styles.content}
      keyboardShouldPersistTaps="handled"
      showsVerticalScrollIndicator={false}
      style={styles.scroll}
    >
      <View style={styles.header}>
        <Text style={workspace.title}>Контент</Text>
        <Text style={workspace.muted}>
          Управляйте опубликованными видео канала.
        </Text>
      </View>

      <View style={workspace.panel}>
        <View style={styles.filters}>
          <View style={workspace.field}>
            <Text style={workspace.label}>
              Поиск на текущей странице
            </Text>
            <TextInput
              placeholder="Название видео"
              placeholderTextColor={colors.textTertiary}
              style={workspace.input}
              value={search}
              onChangeText={setSearch}
            />
          </View>

          <View style={workspace.field}>
            <Text style={workspace.label}>Категория</Text>
            <SelectMenu
              disabled={categories.isPending || categories.isError}
              label="Категория"
              onChange={(value) => {
                setCategoryId(value);
                setPage(1);
              }}
              options={categoryOptions}
              value={categoryId}
            />
          </View>

          <View style={workspace.field}>
            <Text style={workspace.label}>Сортировка</Text>
            <SelectMenu
              label="Сортировка"
              onChange={(value) => {
                setSort(value);
                setPage(1);
              }}
              options={sortOptions}
              value={sort}
            />
          </View>
        </View>

        {categories.isError && (
          <WorkspaceError
            error={categories.error}
            onRetry={() => void categories.refetch()}
          />
        )}

        {notice.length > 0 && (
          <Text style={workspace.success}>{notice}</Text>
        )}

        {query.isPending || isUpdating ? (
          <WorkspaceLoading label="Загрузка видео" />
        ) : query.isError ? (
          <WorkspaceError
            error={query.error}
            onRetry={() => void query.refetch()}
          />
        ) : visible.length ? (
          <StudioVideoTable
            categories={categories.data ?? []}
            items={visible}
            onDelete={(video) => {
              setNotice("");
              setSelected(video);
            }}
          />
        ) : (
          <View style={styles.empty}>
            <Film color={colors.textSecondary} size={sizes.iconXl} />
            <Text style={styles.emptyTitle}>
              {keyword
                ? "На этой странице ничего не найдено"
                : categoryId
                  ? "В этой категории нет видео"
                  : "На канале пока нет видео"}
            </Text>
            {keyword.length > 0 && (
              <Pressable
                accessibilityRole="button"
                onPress={() => setSearch("")}
                style={({ pressed }) => [
                  workspace.button,
                  pressed && workspace.buttonPressed,
                ]}
              >
                <Text style={workspace.buttonText}>
                  Очистить поиск
                </Text>
              </Pressable>
            )}
            {keyword.length === 0 && categoryId.length > 0 && (
              <Pressable
                accessibilityRole="button"
                onPress={() => {
                  setCategoryId("");
                  setPage(1);
                }}
                style={({ pressed }) => [
                  workspace.button,
                  pressed && workspace.buttonPressed,
                ]}
              >
                <Text style={workspace.buttonText}>
                  Все категории
                </Text>
              </Pressable>
            )}
          </View>
        )}

        {result && !query.isError && (
          <View style={styles.pagination}>
            <Text style={styles.paginationText}>
              Страница {Math.min(page, totalPages)} из {totalPages} · Видео:{" "}
              {result.totalCount}
            </Text>
            <View style={styles.paginationActions}>
              <Pressable
                accessibilityLabel="Предыдущая страница"
                accessibilityRole="button"
                accessibilityState={{ disabled: page <= 1 || isUpdating }}
                disabled={page <= 1 || isUpdating}
                onPress={() => setPage(page - 1)}
                style={({ pressed }) => [
                  workspace.iconButton,
                  pressed && workspace.iconButtonPressed,
                  (page <= 1 || isUpdating) && workspace.disabled,
                ]}
              >
                <ChevronLeft color={colors.textPrimary} size={sizes.iconSm} />
              </Pressable>
              <Pressable
                accessibilityLabel="Следующая страница"
                accessibilityRole="button"
                accessibilityState={{
                  disabled: page >= totalPages || isUpdating,
                }}
                disabled={page >= totalPages || isUpdating}
                onPress={() => setPage(page + 1)}
                style={({ pressed }) => [
                  workspace.iconButton,
                  pressed && workspace.iconButtonPressed,
                  (page >= totalPages || isUpdating) &&
                    workspace.disabled,
                ]}
              >
                <ChevronRight color={colors.textPrimary} size={sizes.iconSm} />
              </Pressable>
            </View>
          </View>
        )}
      </View>

      {selected && (
        <DeleteVideoDialog
          key={selected.id}
          onClose={() => setSelected(null)}
          onDeleted={() => {
            setSelected(null);
            setNotice("Видео удалено.");
          }}
          userId={userId}
          video={selected}
        />
      )}
    </ScrollView>
  );
}
