import { Route } from 'react-router-dom'
import { Guard } from '../account/components/accountUi'
import { VehicleSearchPage, VehiclePublicDetailPage } from './pages/VehiclePublicPages'
import { VehicleManagementList, VehicleManagementDetail, VehicleFormPage } from './pages/VehicleManagementPages'
export const vehicleRoutes = <>
  <Route path="vehicles" element={<VehicleSearchPage/>}/>
  <Route path="vehicles/:vehicleId" element={<VehiclePublicDetailPage/>}/>
  <Route path="owner/vehicles" element={<Guard owner><VehicleManagementList key="owner" view="owner"/></Guard>}/>
  <Route path="owner/vehicles/new" element={<Guard owner><VehicleFormPage/></Guard>}/>
  <Route path="owner/vehicles/:vehicleId" element={<Guard owner><VehicleManagementDetail key="owner" view="owner"/></Guard>}/>
  <Route path="owner/vehicles/:vehicleId/edit" element={<Guard owner><VehicleFormPage/></Guard>}/>
  <Route path="admin/vehicles" element={<Guard admin><VehicleManagementList key="admin" view="admin"/></Guard>}/>
  <Route path="admin/vehicles/:vehicleId" element={<Guard admin><VehicleManagementDetail key="admin" view="admin"/></Guard>}/>
</>
