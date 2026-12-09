import React, { createContext, useContext, useState, useCallback } from 'react';
import { AlertCircle, HelpCircle, CheckCircle2, Info } from 'lucide-react';

const DialogContext = createContext(null);

export const DialogProvider = ({ children }) => {
  const [dialogState, setDialogState] = useState({
    isOpen: false,
    title: '',
    message: '',
    type: 'alert', // 'alert' | 'confirm'
    confirmText: 'Confirm',
    cancelText: 'Cancel',
    closeText: 'Close',
    variant: 'primary', // 'primary' | 'danger' | 'warning'
    resolve: null
  });

  const showNotification = useCallback((message, title = 'SIMS Notification', variant = 'primary') => {
    return new Promise((resolve) => {
      setDialogState({
        isOpen: true,
        title: title || 'SIMS Notification',
        message,
        type: 'alert',
        closeText: 'Close',
        variant,
        resolve
      });
    });
  }, []);

  const showConfirmation = useCallback(
    (message, title = 'Confirm Action', options = {}) => {
      return new Promise((resolve) => {
        setDialogState({
          isOpen: true,
          title: title || 'Confirm Action',
          message,
          type: 'confirm',
          confirmText: options.confirmText || 'Confirm',
          cancelText: options.cancelText || 'Cancel',
          variant: options.variant || 'danger',
          resolve
        });
      });
    },
    []
  );

  const handleClose = () => {
    if (dialogState.resolve) {
      dialogState.resolve(false);
    }
    setDialogState((prev) => ({ ...prev, isOpen: false }));
  };

  const handleConfirm = () => {
    if (dialogState.resolve) {
      dialogState.resolve(true);
    }
    setDialogState((prev) => ({ ...prev, isOpen: false }));
  };

  return (
    <DialogContext.Provider
      value={{
        alert: showNotification,
        confirm: showConfirmation,
        showNotification,
        showConfirmation
      }}
    >
      {children}
      {dialogState.isOpen && (
        <div
          className="position-fixed top-0 start-0 w-100 h-100 d-flex align-items-center justify-content-center"
          style={{
            backgroundColor: 'rgba(15, 23, 42, 0.65)',
            zIndex: 9999,
            backdropFilter: 'blur(3px)'
          }}
          onClick={handleClose}
        >
          <div
            className="sims-dialog-box card border-0 shadow-lg rounded-4 overflow-hidden animate__animated animate__fadeInUp"
            style={{
              width: '90%',
              maxWidth: 440,
              backgroundColor: '#ffffff'
            }}
            onClick={(e) => e.stopPropagation()}
            role="dialog"
            aria-modal="true"
          >
            <div className="card-body p-4 text-center">
              {/* Icon badge */}
              <div
                className="d-inline-flex align-items-center justify-content-center rounded-circle p-3 mb-3"
                style={{
                  backgroundColor:
                    dialogState.variant === 'danger'
                      ? 'rgba(239, 68, 68, 0.12)'
                      : dialogState.variant === 'warning'
                      ? 'rgba(245, 158, 11, 0.12)'
                      : 'rgba(13, 148, 136, 0.12)',
                  color:
                    dialogState.variant === 'danger'
                      ? '#ef4444'
                      : dialogState.variant === 'warning'
                      ? '#f59e0b'
                      : 'var(--sims-accent, #0d9488)'
                }}
              >
                {dialogState.type === 'confirm' ? (
                  <HelpCircle size={36} />
                ) : dialogState.variant === 'danger' ? (
                  <AlertCircle size={36} />
                ) : (
                  <Info size={36} />
                )}
              </div>

              {/* Title */}
              <h5 className="fw-bold text-dark mb-2">{dialogState.title}</h5>

              {/* Message */}
              <p className="text-secondary small mb-4 px-2" style={{ whiteSpace: 'pre-line', lineHeight: '1.5' }}>
                {dialogState.message}
              </p>

              {/* Action buttons */}
              {dialogState.type === 'confirm' ? (
                <div className="d-flex justify-content-center gap-2 pt-1">
                  <button
                    type="button"
                    className="btn btn-light px-4 py-2 rounded-3 fw-medium w-50"
                    onClick={handleClose}
                  >
                    {dialogState.cancelText}
                  </button>
                  <button
                    type="button"
                    className={`btn ${
                      dialogState.variant === 'danger' ? 'btn-danger' : 'btn-sims-primary'
                    } px-4 py-2 rounded-3 fw-medium w-50`}
                    onClick={handleConfirm}
                  >
                    {dialogState.confirmText}
                  </button>
                </div>
              ) : (
                <div className="d-flex justify-content-center pt-1">
                  <button
                    type="button"
                    className="btn btn-sims-primary px-5 py-2 rounded-3 fw-medium"
                    onClick={handleClose}
                  >
                    {dialogState.closeText}
                  </button>
                </div>
              )}
            </div>
          </div>
        </div>
      )}
    </DialogContext.Provider>
  );
};

export const useDialog = () => {
  const context = useContext(DialogContext);
  if (!context) {
    throw new Error('useDialog must be used within a DialogProvider');
  }
  return context;
};
