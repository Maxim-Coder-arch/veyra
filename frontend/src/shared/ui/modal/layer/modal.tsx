"use client";

import { X } from "lucide-react";
import { useEffect, useId, useRef, type MouseEvent, type ReactNode, } from "react";

import styles from "../styles/modal.module.scss";

interface ModalProps {
    children?: ReactNode;
    onClose: () => void;
    open: boolean;
    title: string;
    closeDisabled?: boolean;
}

export function Modal({ children, onClose, open, title, closeDisabled = false }: ModalProps) {
    const dialogRef = useRef<HTMLDialogElement>(null);
    const titleId = useId();

    useEffect(() => {
        const dialog = dialogRef.current;

        if (!dialog) return;

        if (open && !dialog.open) { dialog.showModal(); }

        if (!open && dialog.open) { dialog.close(); }
    }, [open]);

    function handleBackdropClick(event: MouseEvent<HTMLDialogElement>) {
        if (!closeDisabled && event.target === event.currentTarget) { onClose(); }
    }

    return (
        <dialog
            aria-labelledby={titleId}
            className={styles["modal"]}
            onCancel={(event) => { event.preventDefault(); if (!closeDisabled) onClose(); }}
            onClick={handleBackdropClick}
            onClose={onClose}
            ref={dialogRef}
        >
            <div className={styles["content"]}>
                <header className={styles["header"]}>
                    <h2 className={styles["title"]} id={titleId}>
                        {title}
                    </h2>

                    <button
                        aria-label="Закрыть"
                        className={styles["close"]}
                        disabled={closeDisabled}
                        onClick={onClose}
                        type="button"
                    >
                        <X aria-hidden="true" />
                    </button>
                </header>

                <div className={styles["body"]}>{children}</div>
            </div>
        </dialog>
    );
}