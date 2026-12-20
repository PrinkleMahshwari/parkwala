import { useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { dashboardService } from '../../services/dashboardService.js';
import { getFriendlyError } from '../../utils/errorMessages.js';

export default function OwnerWalletTab({ walletBalance = 0, onRefresh }) {
  const [methods, setMethods] = useState([]);
  const [txns, setTxns] = useState([]);
  const [methodForm, setMethodForm] = useState({
    methodType: 'JazzCash',
    accountTitle: '',
    maskedAccountNumber: '',
    providerName: 'JazzCash',
  });
  const [withdrawAmount, setWithdrawAmount] = useState('');
  const [selectedMethodId, setSelectedMethodId] = useState('');

  const load = () => {
    dashboardService
      .getPaymentMethods()
      .then((list) => {
        const arr = Array.isArray(list) ? list : [];
        setMethods(arr);
        if (arr[0] && !selectedMethodId) setSelectedMethodId(String(arr[0].id));
      })
      .catch(() => setMethods([]));

    dashboardService
      .getOwnerTransactions()
      .then((list) => setTxns(Array.isArray(list) ? list : []))
      .catch(() => setTxns([]));
  };

  useEffect(() => {
    load();
  }, []);

  const handleAddMethod = async (e) => {
    e.preventDefault();
    try {
      await dashboardService.addPaymentMethod(methodForm);
      toast.success('Payout method added.');
      setMethodForm({ methodType: 'JazzCash', accountTitle: '', maskedAccountNumber: '', providerName: 'JazzCash' });
      load();
    } catch (err) {
      toast.error(getFriendlyError(err, 'Could not add payout method.'));
    }
  };

  const handleWithdraw = async (e) => {
    e.preventDefault();
    const amount = Number(withdrawAmount);
    if (!amount || amount <= 0) return toast.error('Enter a valid amount.');
    try {
      await dashboardService.requestWithdrawal({
        amount,
        paymentMethodId: selectedMethodId ? Number(selectedMethodId) : undefined,
      });
      toast.success('Withdrawal requested.');
      setWithdrawAmount('');
      load();
      onRefresh?.();
    } catch (err) {
      toast.error(getFriendlyError(err, 'Withdrawal failed.'));
    }
  };

  return (
    <div className="pw-panel">
      <div className="pw-kpi-grid" style={{ marginBottom: 20 }}>
        <div className="pw-kpi-card">
          <span>Available Wallet (PKR)</span>
          <strong>{walletBalance}</strong>
        </div>
      </div>

      <h3 className="pw-section-title" style={{ marginBottom: 10 }}>Request Withdrawal</h3>
      <form onSubmit={handleWithdraw} className="pw-toolbar" style={{ marginBottom: 24 }}>
        <input
          type="number"
          min={1}
          placeholder="Amount (PKR)"
          value={withdrawAmount}
          onChange={(e) => setWithdrawAmount(e.target.value)}
        />
        <select value={selectedMethodId} onChange={(e) => setSelectedMethodId(e.target.value)}>
          <option value="">Select payout method</option>
          {methods.map((m) => (
            <option key={m.id} value={m.id}>
              {m.providerName || m.methodType} — {m.maskedAccountNumber}
            </option>
          ))}
        </select>
        <button type="submit" className="pw-btn pw-btn-green">Request Payout</button>
      </form>

      <h3 className="pw-section-title" style={{ marginBottom: 10 }}>Add Payout Method</h3>
      <form onSubmit={handleAddMethod} className="pw-toolbar" style={{ marginBottom: 24 }}>
        <select
          value={methodForm.methodType}
          onChange={(e) => setMethodForm({ ...methodForm, methodType: e.target.value, providerName: e.target.value })}
        >
          <option value="JazzCash">JazzCash</option>
          <option value="EasyPaisa">EasyPaisa</option>
          <option value="NayaPay">NayaPay</option>
          <option value="BankTransfer">Bank Transfer</option>
        </select>
        <input
          required
          placeholder="Account title"
          value={methodForm.accountTitle}
          onChange={(e) => setMethodForm({ ...methodForm, accountTitle: e.target.value })}
        />
        <input
          required
          placeholder="Masked number (e.g. 0300-****891)"
          value={methodForm.maskedAccountNumber}
          onChange={(e) => setMethodForm({ ...methodForm, maskedAccountNumber: e.target.value })}
        />
        <button type="submit" className="pw-btn pw-btn-primary">Save Method</button>
      </form>

      <h3 className="pw-section-title" style={{ marginBottom: 10 }}>Transaction History</h3>
      <div className="pw-table-wrap">
        <table className="pw-table">
          <thead>
            <tr>
              <th>Ref</th>
              <th>Type</th>
              <th>Amount (PKR)</th>
              <th>Status</th>
            </tr>
          </thead>
          <tbody>
            {txns.length === 0 ? (
              <tr><td colSpan={4}>No transactions yet.</td></tr>
            ) : (
              txns.map((t) => (
                <tr key={t.id}>
                  <td>{t.referenceCode}</td>
                  <td>{t.type}</td>
                  <td>{t.amount}</td>
                  <td>{t.status}</td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
}