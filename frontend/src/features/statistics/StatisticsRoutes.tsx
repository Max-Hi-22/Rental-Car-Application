/* eslint-disable react-refresh/only-export-components -- route definitions */
import { Route } from 'react-router-dom'
import { useAuth } from '../account/components/useAuth'
import { Guard } from '../account/components/accountUi'
import { OwnerStatisticsPage } from './pages/OwnerStatisticsPage'

function StatisticsScreen({ area }: { area: 'owner' | 'admin' }) {
  const { session } = useAuth()
  return <Guard owner={area === 'owner'} admin={area === 'admin'}><OwnerStatisticsPage key={`${area}-${session?.account.accountId ?? ''}`} area={area}/></Guard>
}

export const statisticsRoutes = <>
  <Route path="owner/statistics" element={<StatisticsScreen area="owner"/>}/>
  <Route path="admin/statistics" element={<StatisticsScreen area="admin"/>}/>
</>
