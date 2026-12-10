import { Route } from 'react-router-dom'
import { Guard } from '../account/components/accountUi'
import { MyTransactionsPage } from './pages/MyTransactionsPage'
import { OwnerSettlementsPage } from './pages/OwnerSettlementsPage'
import { PaymentAdminPage } from './pages/PaymentAdminPage'
import { PaymentSimulationPage } from './pages/PaymentSimulationPage'
import { PaymentResultPage } from './pages/PaymentResultPage'

export const paymentRoutes = (
  <>
    <Route path="payment/simulate" element={<Guard><PaymentSimulationPage /></Guard>} />
    <Route
      path="payment/result"
      element={
        <Guard>
          <PaymentResultPage />
        </Guard>
      }
    />
    <Route
      path="payments/my-transactions"
      element={
        <Guard>
          <MyTransactionsPage />
        </Guard>
      }
    />
    <Route
      path="owner/settlements"
      element={
        <Guard owner>
          <OwnerSettlementsPage />
        </Guard>
      }
    />
    <Route
      path="admin/payments"
      element={
        <Guard admin>
          <PaymentAdminPage />
        </Guard>
      }
    />
  </>
)