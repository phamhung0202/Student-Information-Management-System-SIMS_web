import React, { useState } from 'react';
import { Check, Copy, UserCheck, ShieldCheck, Key, Mail, Hash, User } from 'lucide-react';

export const AccountCredentialsModal = ({ isOpen, onClose, data }) => {
  const [copiedField, setCopiedField] = useState(null);

  if (!isOpen || !data) return null;

  const handleCopy = (text, fieldName) => {
    if (!text) return;
    navigator.clipboard.writeText(text);
    setCopiedField(fieldName);
    setTimeout(() => {
      setCopiedField(null);
    }, 2000);
  };

  const handleCopyAll = () => {
    const fullText = `Full name: ${data.fullName}\nRole: ${data.role}\nID: ${data.code}\nLogin email: ${data.email}\nTemporary password: ${data.temporaryPassword}`;
    handleCopy(fullText, 'all');
  };

  return (
    <div className="modal show d-block" tabIndex="-1" style={{ backgroundColor: 'rgba(0,0,0,0.55)' }}>
      <div className="modal-dialog modal-dialog-centered">
        <div className="modal-content border-0 shadow-lg rounded-4 overflow-hidden">
          {/* Header */}
          <div className="modal-header border-bottom px-4 py-3 bg-light">
            <div className="d-flex align-items-center gap-2">
              <div className="p-2 rounded-circle bg-success bg-opacity-10 text-success">
                <ShieldCheck size={22} />
              </div>
              <div>
                <h5 className="modal-title fw-bold text-dark mb-0">Account created successfully</h5>
                <small className="text-muted">SIMS sign-in details</small>
              </div>
            </div>
            <button type="button" className="btn-close" onClick={onClose}></button>
          </div>

          {/* Body */}
          <div className="modal-body p-4">
            <div className="alert alert-success d-flex align-items-start gap-2 py-2 px-3 small rounded-3 mb-4">
              <UserCheck size={18} className="text-success mt-1 flex-shrink-0" />
              <div>
                The profile has been saved and the <strong>@btec.edu.vn</strong> account is now active. Copy or share these credentials with the user.
              </div>
            </div>

            <div className="bg-light p-3 rounded-3 border mb-3">
              <div className="row g-3">
                {/* Full name & role */}
                <div className="col-12 d-flex justify-content-between align-items-center border-bottom pb-2">
                  <span className="small text-muted d-flex align-items-center gap-2">
                    <User size={15} /> Full name:
                  </span>
                  <span className="fw-bold text-dark">{data.fullName}</span>
                </div>

                <div className="col-12 d-flex justify-content-between align-items-center border-bottom pb-2">
                  <span className="small text-muted d-flex align-items-center gap-2">
                    <UserCheck size={15} /> Account role:
                  </span>
                  <span className="badge bg-primary bg-opacity-10 text-primary fw-bold">
                    {data.role === 'Student' ? 'Student' : (data.role === 'Lecturer' ? 'Lecturer' : data.role)}
                  </span>
                </div>

                {/* Code */}
                <div className="col-12 d-flex justify-content-between align-items-center border-bottom pb-2">
                  <span className="small text-muted d-flex align-items-center gap-2">
                    <Hash size={15} /> {data.role === 'Student' ? 'Student ID:' : 'Lecturer ID:'}
                  </span>
                  <div className="d-flex align-items-center gap-2">
                    <span className="font-monospace fw-bold text-teal" style={{ color: 'var(--sims-accent)' }}>
                      {data.code}
                    </span>
                    <button 
                      type="button" 
                      onClick={() => handleCopy(data.code, 'code')} 
                      className="btn btn-sm btn-link p-0 text-secondary"
                      title="Copy ID"
                    >
                      {copiedField === 'code' ? <Check size={15} className="text-success" /> : <Copy size={15} />}
                    </button>
                  </div>
                </div>

                {/* Email */}
                <div className="col-12 d-flex justify-content-between align-items-center border-bottom pb-2">
                  <span className="small text-muted d-flex align-items-center gap-2">
                    <Mail size={15} /> School email (@btec.edu.vn):
                  </span>
                  <div className="d-flex align-items-center gap-2">
                    <span className="font-monospace fw-semibold text-primary">
                      {data.email}
                    </span>
                    <button 
                      type="button" 
                      onClick={() => handleCopy(data.email, 'email')} 
                      className="btn btn-sm btn-link p-0 text-secondary"
                      title="Copy email"
                    >
                      {copiedField === 'email' ? <Check size={15} className="text-success" /> : <Copy size={15} />}
                    </button>
                  </div>
                </div>

                {/* Temporary Password */}
                <div className="col-12 d-flex justify-content-between align-items-center pt-1">
                  <span className="small text-muted d-flex align-items-center gap-2">
                    <Key size={15} /> Temporary password:
                  </span>
                  <div className="d-flex align-items-center gap-2">
                    <span className="badge bg-warning bg-opacity-25 text-dark font-monospace px-2 py-1 fs-6">
                      {data.temporaryPassword}
                    </span>
                    <button 
                      type="button" 
                      onClick={() => handleCopy(data.temporaryPassword, 'pwd')} 
                      className="btn btn-sm btn-link p-0 text-secondary"
                      title="Copy password"
                    >
                      {copiedField === 'pwd' ? <Check size={15} className="text-success" /> : <Copy size={15} />}
                    </button>
                  </div>
                </div>
              </div>
            </div>

            <div className="text-center text-muted small">
              <Key size={13} className="me-1" />
              The default password is the same as the ID ({data.code}). The user can sign in with these credentials.
            </div>
          </div>

          {/* Footer */}
          <div className="modal-footer border-top px-4 py-3 d-flex justify-content-between">
            <button 
              type="button" 
              className="btn btn-outline-secondary d-flex align-items-center gap-2"
              onClick={handleCopyAll}
            >
              {copiedField === 'all' ? (
                <>
                  <Check size={16} className="text-success" /> All details copied!
                </>
              ) : (
                <>
                  <Copy size={16} /> Copy all details
                </>
              )}
            </button>
            <button type="button" className="btn btn-sims-primary" onClick={onClose}>
              Done & Close
            </button>
          </div>
        </div>
      </div>
    </div>
  );
};
